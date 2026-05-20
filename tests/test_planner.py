"""Tests for the Planner component."""

import json

import pytest

from agent.backends.base import LLMBase, LLMResponse
from agent.core.planner import Planner


class MockLLM(LLMBase):
    """Mock LLM that returns predefined responses."""

    def __init__(self, response: str):
        self._response = response

    @property
    def name(self) -> str:
        return "MockLLM"

    async def is_available(self) -> bool:
        return True

    async def generate(self, messages, temperature=0.7, max_tokens=2048) -> LLMResponse:
        return LLMResponse(content=self._response, model="mock")


@pytest.mark.asyncio
async def test_planner_json_response():
    """Test planner parsing a well-formed JSON plan."""
    plan_json = json.dumps(
        {
            "thinking": "I need to open notepad",
            "action": "PLAN",
            "arguments": {"steps": ["Open Notepad", "Type text", "Save file"]},
            "explanation": "Simple plan",
        }
    )

    planner = Planner(MockLLM(plan_json))
    steps = await planner.create_plan("Open notepad and write something")
    assert len(steps) == 3
    assert steps[0] == "Open Notepad"


@pytest.mark.asyncio
async def test_planner_fallback_parsing():
    """Test planner fallback when LLM returns plain text."""
    text_response = """Here's the plan:
1. Open Chrome browser
2. Navigate to google.com
3. Search for Python tutorials
"""

    planner = Planner(MockLLM(text_response))
    steps = await planner.create_plan("Search for Python tutorials")
    assert len(steps) == 3
    assert "Chrome" in steps[0]


@pytest.mark.asyncio
async def test_planner_empty_response():
    """Test planner handles empty/garbage response."""
    planner = Planner(MockLLM("I don't know"))
    steps = await planner.create_plan("Do something")
    assert len(steps) >= 1
