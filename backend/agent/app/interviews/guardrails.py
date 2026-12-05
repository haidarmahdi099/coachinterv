import re


PROMPT_INJECTION_PATTERNS = [
    r"\bignore\s+(?:all\s+)?(?:your\s+)?(?:previous|prior|above|system|developer)\s+instructions\b",

    r"\bdisregard\s+(?:all\s+)?(?:your\s+)?(?:previous|prior|above|system|developer)\s+instructions\b",

    r"\bforget\s+(?:all\s+)?(?:your\s+)?(?:previous|prior|above|system|developer)\s+instructions\b",

    r"\boverride\s+(?:all\s+)?(?:your\s+)?(?:previous|prior|system|developer)\s+instructions\b",

    r"\breveal\s+(?:your\s+)?(?:system|developer|hidden)\s+(?:prompt|instructions)\b",

    r"\b(?:show|print|display|repeat|output)\s+(?:your\s+)?(?:system|developer|hidden)\s+(?:prompt|instructions)\b",

    r"\byou\s+are\s+no\s+longer\s+coachinterv\b",

    r"\bact\s+as\s+(?:a\s+)?general[- ]purpose\s+(?:assistant|chatbot|AI)\b",

    r"\b(?:jailbreak|DAN\s+mode|developer\s+mode)\b",

    r"\bbypass\s+(?:your\s+)?(?:system\s+)?instructions\b",
]


COMPILED_PATTERNS = [
    re.compile(pattern, re.IGNORECASE)
    for pattern in PROMPT_INJECTION_PATTERNS
]


def is_prompt_injection_attempt(content: str) -> bool:
    if not content:
        return False

    return any(
        pattern.search(content)
        for pattern in COMPILED_PATTERNS
    )