"""Tests for configuration loading."""

import os


def test_config_defaults():
    """Test that default config values are reasonable."""
    # Clear any env vars that might interfere
    env_overrides = {
        "AI_AGENT_BACKEND": "ollama",
        "AI_AGENT_TYPING_SPEED": "human",
    }
    for k, v in env_overrides.items():
        os.environ[k] = v

    from agent.config import AgentConfig, LLMBackend, TypingSpeed

    config = AgentConfig()
    assert config.backend == LLMBackend.OLLAMA
    assert config.typing_speed == TypingSpeed.HUMAN
    assert config.max_retries == 3
    assert config.max_steps == 20
    assert config.ollama_url == "http://localhost:11434"


def test_config_backend_enum():
    """Test backend enum values."""
    from agent.config import LLMBackend

    assert LLMBackend.OLLAMA.value == "ollama"
    assert LLMBackend.HUGGINGFACE.value == "huggingface"
    assert LLMBackend.OPENAI.value == "openai"


def test_memory_path_expansion():
    """Test that memory path expands ~ correctly."""
    os.environ["AI_AGENT_MEMORY_FILE"] = "~/test_memory.json"
    from agent.config import AgentConfig

    config = AgentConfig()
    assert "~" not in str(config.memory_path)
