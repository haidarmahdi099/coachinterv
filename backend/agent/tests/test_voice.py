import asyncio
import unittest
from uuid import UUID, uuid4

import httpx

from app.voice.agent import (
    DISCOVERY_FIELDS,
    DiscoveryVoiceAgent,
    TechnicalInterviewVoiceAgent,
    event_identifier,
)
from app.voice.discovery_backend import DiscoveryBackend
from app.voice.backend_client import VoiceBackendClient
from app.voice.interview_backend import InterviewBackend
from app.voice.persistence import OrderedPersistenceQueue
from app.voice.worker import resolve_session


class FakeClient:
    def __init__(self):
        self.calls = []

    async def post_json(self, path, payload):
        self.calls.append(("POST", path, payload))
        return {"id": str(uuid4()), "status": "Completed"}

    async def get_json(self, path):
        self.calls.append(("GET", path, None))
        return {"sessionId": path.rsplit("/", 2)[-2]}


class VoiceIntegrationTests(unittest.IsolatedAsyncioTestCase):
    async def test_backend_client_auth_payload_errors_and_cleanup(self):
        requests = []

        def handler(request):
            requests.append(request)
            if request.url.path.endswith("failure"):
                return httpx.Response(503, json={"message": "unavailable"})
            return httpx.Response(200, json={"accepted": True})

        client = VoiceBackendClient(
            transport=httpx.MockTransport(handler),
            base_url="https://backend.invalid/api",
            api_key="test-worker-key",
        )
        self.assertEqual(await client.post_json("probe", {"role": 1}), {"accepted": True})
        request = requests[0]
        self.assertEqual(request.headers["X-Voice-Worker-Api-Key"], "test-worker-key")
        self.assertEqual(request.read(), b'{"role":1}')
        with self.assertRaises(httpx.HTTPStatusError):
            await client.get_json("failure")
        await client.close()
        self.assertTrue(client._client.is_closed)

    async def test_discovery_progress_and_numeric_role_serialization(self):
        client = FakeClient()
        backend = DiscoveryBackend(client)
        session_id = uuid4()
        await backend.update_progress(session_id, list(DISCOVERY_FIELDS), [], [])
        await backend.persist_message(session_id, "lk:1", "Candidate", "I build APIs")
        self.assertEqual(client.calls[0][1], f"api/discovery/sessions/{session_id}/voice/progress")
        self.assertEqual(client.calls[0][2]["completedFields"], list(DISCOVERY_FIELDS))
        self.assertEqual(client.calls[1][2]["role"], 1)
        await backend.persist_message(session_id, "lk:2", "Assistant", "Tell me more")
        self.assertEqual(client.calls[2][2]["role"], 2)

    async def test_interview_context_completion_and_message_relationships(self):
        client = FakeClient()
        backend = InterviewBackend(client)
        session_id, topic_id, reply_id = uuid4(), uuid4(), uuid4()
        await backend.get_context(session_id)
        await backend.persist_message(
            session_id, "lk:assistant", "Assistant", "Explain indexing",
            action="Question", topic_id=topic_id,
        )
        await backend.persist_message(
            session_id, "lk:candidate", "Candidate", "B-trees",
            reply_to_message_id=reply_id,
        )
        await backend.complete(session_id)
        assistant = client.calls[1][2]
        candidate = client.calls[2][2]
        self.assertEqual(assistant["role"], 2)
        self.assertEqual(assistant["action"], 1)
        self.assertEqual(assistant["interviewPlanTopicId"], str(topic_id))
        self.assertEqual(candidate["role"], 1)
        self.assertEqual(candidate["replyToMessageId"], str(reply_id))
        self.assertEqual(client.calls[3][1], f"api/interview-sessions/{session_id}/voice/complete")

    async def test_agents_expose_independent_voice_tools(self):
        client = FakeClient()
        discovery = DiscoveryVoiceAgent(uuid4(), DiscoveryBackend(client))
        interview = TechnicalInterviewVoiceAgent(
            uuid4(),
            InterviewBackend(client),
            {"topics": [{"id": str(uuid4()), "name": "Python", "sequence": 1}]},
        )
        discovery_tools = {tool.info.name for tool in discovery.tools}
        interview_tools = {tool.info.name for tool in interview.tools}
        self.assertEqual(discovery_tools, {"submit_discovery_progress"})
        self.assertEqual(interview_tools, {"classify_interview_response", "complete_interview"})
        self.assertIn("AI Candidate Discovery Interviewer", discovery.instructions)
        self.assertIn("AI Technical Interviewer", interview.instructions)

    async def test_worker_session_routing_and_stable_event_ids(self):
        session_id = uuid4()
        self.assertEqual(
            resolve_session(f"coachinterv-interview-{session_id}"),
            ("interview", session_id),
        )
        with self.assertRaises(ValueError):
            resolve_session("unrelated-room")
        self.assertEqual(
            event_identifier("room", "candidate", "item-1", "Hello"),
            event_identifier("room", "candidate", "item-1", "Hello"),
        )
        self.assertLessEqual(len(event_identifier("x" * 140, "assistant", None, "same")), 150)

    async def test_redirect_is_not_used_as_candidate_reply_reference(self):
        client = FakeClient()
        session_id = uuid4()
        agent = TechnicalInterviewVoiceAgent(
            session_id,
            InterviewBackend(client),
            {"topics": [{"id": str(uuid4()), "name": "Python", "sequence": 1}]},
        )
        agent.classification.action = "Redirect"
        agent.classification.topic_id = None
        await agent.persist_assistant_item("lk:redirect", "Let's return to the interview.")
        await agent.persist_candidate_transcript("lk:candidate", "Okay.")
        self.assertNotIn("replyToMessageId", client.calls[1][2])

    async def test_persistence_queue_orders_messages_and_deduplicates_events(self):
        queue = OrderedPersistenceQueue(uuid4())
        saved = []

        async def save(value):
            await asyncio.sleep(0)
            saved.append(value)
            return {"id": value}

        first = queue.enqueue("event-1", "assistant", lambda: save("assistant"))
        duplicate = queue.enqueue("event-1", "assistant", lambda: save("duplicate"))
        queue.enqueue("event-2", "candidate", lambda: save("candidate"))
        self.assertIs(first, duplicate)
        self.assertTrue(await queue.flush())
        self.assertEqual(saved, ["assistant", "candidate"])
        self.assertTrue(await queue.close())

    async def test_persistence_queue_reports_failed_write_to_flush_barrier(self):
        queue = OrderedPersistenceQueue(uuid4())

        async def fail():
            raise ValueError("simulated backend validation error")

        queue.enqueue("event-fail", "candidate", fail)
        self.assertFalse(await queue.flush())
        self.assertFalse(await queue.close())

    async def test_failed_event_is_retried_before_flush_succeeds(self):
        queue = OrderedPersistenceQueue(uuid4())
        calls = 0

        async def fail_once():
            nonlocal calls
            calls += 1
            if calls == 1:
                raise ValueError("simulated first attempt failure")
            return {"id": "saved"}

        queue.enqueue("event-retry", "candidate", fail_once)
        self.assertTrue(await queue.flush())
        self.assertEqual(calls, 2)
        await queue.close()

    async def test_discovery_progress_waits_for_transcript_queue(self):
        client = FakeClient()
        backend = DiscoveryBackend(client)
        session_id = uuid4()
        queue = OrderedPersistenceQueue(session_id)
        agent = DiscoveryVoiceAgent(session_id, backend, flush_transcripts=queue.flush)
        queue.enqueue(
            "candidate-event",
            "candidate",
            lambda: backend.persist_message(
                session_id, "candidate-event", "Candidate", "I have five years of experience."
            ),
        )
        await agent.submit_discovery_progress(
            None, list(DISCOVERY_FIELDS), [], []
        )
        self.assertIn("/voice/messages", client.calls[0][1])
        self.assertIn("/voice/progress", client.calls[1][1])
        await queue.close()

    async def test_discovery_progress_stops_when_transcript_write_failed(self):
        client = FakeClient()
        backend = DiscoveryBackend(client)
        session_id = uuid4()
        queue = OrderedPersistenceQueue(session_id)
        agent = DiscoveryVoiceAgent(session_id, backend, flush_transcripts=queue.flush)

        async def fail():
            raise ValueError("simulated failure")

        queue.enqueue("candidate-event", "candidate", fail)
        response = await agent.submit_discovery_progress(
            None, list(DISCOVERY_FIELDS), [], []
        )
        self.assertIn("could not be safely saved", response)
        self.assertEqual(client.calls, [])
        await queue.close()

    async def test_queued_candidate_reply_uses_persisted_question_id(self):
        client = FakeClient()
        session_id = uuid4()
        agent = TechnicalInterviewVoiceAgent(
            session_id,
            InterviewBackend(client),
            {"topics": [{"id": str(uuid4()), "name": "Python", "sequence": 1}]},
        )
        queue = OrderedPersistenceQueue(session_id)
        queue.enqueue(
            "assistant-event",
            "assistant",
            lambda: agent.persist_assistant_item("assistant-event", "Explain indexing."),
        )
        queue.enqueue(
            "candidate-event",
            "candidate",
            lambda: agent.persist_candidate_transcript("candidate-event", "Use a B-tree."),
        )
        self.assertTrue(await queue.flush())
        self.assertEqual(
            client.calls[1][2]["replyToMessageId"],
            str(agent.last_assistant_message_id),
        )
        await queue.close()


if __name__ == "__main__":
    unittest.main()
