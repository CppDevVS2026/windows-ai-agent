"""Tests for LLM backend implementations."""

import pytest

from agent.backends.base import LLMResponse
from agent.backends.huggingface import HuggingFaceBackend
from agent.backends.ollama import OllamaBackend
from agent.backends.openai import OpenAIBackend


def test_ollama_backend_init():
    """Test Ollama backend initialization."""
    backend = OllamaBackend(model="llama3.1", base_url="http://localhost:11434")
    assert backend.model == "llama3.1"
    assert backend.name == "Ollama (llama3.1)"


def test_huggingface_backend_init():
    """Test HuggingFace backend initialization."""
    backend = HuggingFaceBackend(model="meta-llama/Llama-3.1-8B-Instruct", api_token="test")
    assert "Llama-3.1-8B-Instruct" in backend.name


def test_openai_backend_init():
    """Test OpenAI backend initialization."""
    backend = OpenAIBackend(model="gpt-4o", api_key="sk-test")
    assert backend.model == "gpt-4o"
    assert backend.name == "OpenAI (gpt-4o)"


@pytest.mark.asyncio
async def test_openai_unavailable_without_key():
    """Test OpenAI reports unavailable without API key."""
    backend = OpenAIBackend(model="gpt-4o", api_key="")
    assert await backend.is_available() is False


def test_llm_response_dataclass():
    """Test LLMResponse creation."""
    resp = LLMResponse(content="Hello", model="test", tokens_used=10)
    assert resp.content == "Hello"
    assert resp.tokens_used == 10
    assert resp.finish_reason == "stop"
