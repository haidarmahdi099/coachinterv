from __future__ import annotations

import asyncio
import logging
from collections.abc import Callable, Coroutine
from dataclasses import dataclass
from typing import Any
from uuid import UUID

import httpx

logger = logging.getLogger(__name__)


@dataclass
class _MessageWork:
    event_id: str
    role: str
    operation: Callable[[], Coroutine[Any, Any, Any]]
    result: asyncio.Future[Any]


class OrderedPersistenceQueue:
    """Serializes a room's writes and provides flush barriers for agent tools."""

    def __init__(self, session_id: UUID) -> None:
        self._session_id = session_id
        self._items: asyncio.Queue[_MessageWork | asyncio.Future[bool] | None] = asyncio.Queue()
        self._event_results: dict[str, asyncio.Future[Any]] = {}
        self._failed: dict[str, _MessageWork] = {}
        self._closed = False
        self._task = asyncio.create_task(self._run())

    def enqueue(
        self,
        event_id: str,
        role: str,
        operation: Callable[[], Coroutine[Any, Any, Any]],
    ) -> asyncio.Future[Any]:
        if self._closed:
            raise RuntimeError("Persistence queue is closed.")
        existing = self._event_results.get(event_id)
        if existing is not None:
            if not existing.done() or existing.result() is not None:
                return existing
            del self._event_results[event_id]
        future = asyncio.get_running_loop().create_future()
        self._event_results[event_id] = future
        self._items.put_nowait(_MessageWork(event_id, role, operation, future))
        return future

    async def flush(self) -> bool:
        if self._closed:
            return not self._failed
        barrier: asyncio.Future[bool] = asyncio.get_running_loop().create_future()
        self._items.put_nowait(barrier)
        return await barrier

    async def close(self) -> bool:
        if self._closed:
            return not self._failed
        result = await self.flush()
        self._closed = True
        self._items.put_nowait(None)
        await self._task
        return result

    async def _run(self) -> None:
        while True:
            item = await self._items.get()
            try:
                if item is None:
                    return
                if isinstance(item, asyncio.Future):
                    item.set_result(await self._retry_failed())
                    continue
                result = await _persist_with_retry(
                    item.operation,
                    role=item.role,
                    session_id=self._session_id,
                    event_id=item.event_id,
                )
                if result is None:
                    self._failed[item.event_id] = item
                else:
                    self._failed.pop(item.event_id, None)
                if not item.result.done():
                    item.result.set_result(result)
            except Exception as error:
                logger.exception("Unexpected voice persistence queue failure")
                if isinstance(item, _MessageWork) and not item.result.done():
                    self._failed[item.event_id] = item
                    item.result.set_result(None)
                elif isinstance(item, asyncio.Future) and not item.done():
                    item.set_result(False)
            finally:
                self._items.task_done()

    async def _retry_failed(self) -> bool:
        for event_id, work in list(self._failed.items()):
            result = await _persist_with_retry(
                work.operation,
                role=work.role,
                session_id=self._session_id,
                event_id=event_id,
            )
            if result is None:
                continue
            self._failed.pop(event_id, None)
            completed = asyncio.get_running_loop().create_future()
            completed.set_result(result)
            self._event_results[event_id] = completed
        return not self._failed


async def _persist_with_retry(
    operation: Callable[[], Coroutine[Any, Any, Any]],
    *,
    role: str,
    session_id: UUID,
    event_id: str,
) -> Any:
    for attempt in range(3):
        try:
            return await operation()
        except (httpx.TransportError, httpx.TimeoutException) as error:
            failure_type = type(error).__name__
            retry = attempt < 2
        except httpx.HTTPStatusError as error:
            failure_type = type(error).__name__
            retry = attempt < 2 and (
                error.response.status_code == 429 or error.response.status_code >= 500
            )
        except Exception:
            logger.exception(
                "Voice message persistence failed role=%s session=%s event=%s",
                role,
                session_id,
                event_id,
            )
            return None
        if not retry:
            logger.error(
                "Voice message persistence failed role=%s session=%s event=%s error_type=%s",
                role,
                session_id,
                event_id,
                failure_type,
            )
            return None
        await asyncio.sleep(0.5 * (2 ** attempt))
    return None
