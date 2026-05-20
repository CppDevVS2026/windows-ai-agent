"""Tests for the memory store."""

import pytest

from agent.memory.store import MemoryStore


@pytest.fixture
def memory_path(tmp_path):
    return tmp_path / "test_memory.json"


@pytest.fixture
def memory(memory_path):
    return MemoryStore(memory_path)


@pytest.mark.asyncio
async def test_memory_load_empty(memory):
    """Test loading memory from non-existent file."""
    await memory.load()
    assert memory.interactions == []
    assert memory.preferences == {}


@pytest.mark.asyncio
async def test_memory_save_and_load(memory, memory_path):
    """Test saving and loading interactions."""
    await memory.load()
    await memory.save_interaction(
        task="Open notepad",
        actions=[{"action": "App", "success": True}],
        success=True,
    )

    # Reload
    memory2 = MemoryStore(memory_path)
    await memory2.load()
    assert len(memory2.interactions) == 1
    assert memory2.interactions[0]["task"] == "Open notepad"
    assert memory2.interactions[0]["success"] is True


@pytest.mark.asyncio
async def test_memory_shortcuts(memory):
    """Test shortcut storage."""
    await memory.load()
    memory.add_shortcut("np", "Open Notepad")
    assert memory.get_shortcut("np") == "Open Notepad"
    assert memory.get_shortcut("unknown") is None


@pytest.mark.asyncio
async def test_memory_preferences(memory):
    """Test preference storage."""
    await memory.load()
    memory.set_preference("browser", "chrome")
    assert memory.get_preference("browser") == "chrome"
    assert memory.get_preference("missing", "default") == "default"


@pytest.mark.asyncio
async def test_memory_context_retrieval(memory):
    """Test relevant context retrieval."""
    await memory.load()
    await memory.save_interaction("Open Chrome browser", [{"action": "App"}], True)
    await memory.save_interaction("Write a Python script", [{"action": "Shell"}], True)

    context = await memory.get_relevant_context("Open Chrome and search")
    assert "Chrome" in context

    context2 = await memory.get_relevant_context("unrelated task xyz")
    assert context2 == ""
