# Windows AI Agent

**An autonomous, human-like AI agent for Windows.** Just sit back and command it.

Built on top of [Windows-MCP](https://github.com/CursorTouch/Windows-MCP), this agent takes natural language commands and autonomously executes complex tasks on your Windows machine — opening apps, navigating UIs, typing, clicking, managing files, browsing the web, and more.

## Features

- **Autonomous Execution** — Give it a task, it plans and executes step-by-step without hand-holding
- **Human-Like Behavior** — Natural typing speeds, adaptive waits, self-correction, and thoughtful planning
- **Multi-LLM Support** — Works with Ollama (free/local), Hugging Face (free API), or OpenAI
- **Persistent Memory** — Remembers past interactions, learns your preferences
- **Self-Monitoring** — Verifies each action succeeded before moving on, retries on failure
- **Rich CLI** — Beautiful terminal interface with real-time status updates
- **Task Chaining** — Break complex goals into sub-tasks and execute them in sequence
- **Windows-MCP Integration** — Full access to Windows automation: apps, mouse, keyboard, screenshots, shell, clipboard, file system, and more

## Quick Start

### Prerequisites

- Python 3.11+
- Windows 10/11
- [Windows-MCP](https://github.com/CursorTouch/Windows-MCP) server running (or auto-started)
- At least one LLM backend configured

### Installation

```bash
pip install -e .
```

Or with UV:

```bash
uv pip install -e .
```

### Configuration

Create a `.env` file or set environment variables:

```env
# LLM Backend (choose one)
AI_AGENT_BACKEND=ollama          # Options: ollama, huggingface, openai

# Ollama (free, local)
OLLAMA_MODEL=llama3.1
OLLAMA_URL=http://localhost:11434

# Hugging Face (free API)
HF_API_TOKEN=hf_your_token_here
HF_MODEL=meta-llama/Llama-3.1-8B-Instruct

# OpenAI (paid)
OPENAI_API_KEY=sk-your-key-here
OPENAI_MODEL=gpt-4o

# Windows-MCP connection
MCP_TRANSPORT=stdio              # Options: stdio, sse, http
MCP_SERVER_URL=http://localhost:8080  # For sse/http transport

# Agent behavior
AI_AGENT_TYPING_SPEED=human      # Options: instant, human, slow
AI_AGENT_VERBOSE=true
AI_AGENT_MEMORY_FILE=~/.ai_agent_memory.json
```

### Usage

```bash
# Start the agent
ai-agent

# Or run directly
python -m agent
```

Then just type your commands:

```
You: Open Chrome and search for "Python tutorials"
Agent: Planning... I'll open Chrome, navigate to Google, and search for Python tutorials.
  [1/4] Opening Chrome...
  [2/4] Waiting for Chrome to load...
  [3/4] Clicking search bar...
  [4/4] Typing search query and pressing Enter...
  Done! Chrome is showing Python tutorial results.

You: Download the first PDF you find
Agent: Planning... I'll scan the results, find the first PDF link, and download it.
  ...
```

## Architecture

```
┌─────────────────────────────────────────────────┐
│                   CLI Interface                   │
│              (Rich + Prompt Toolkit)              │
├─────────────────────────────────────────────────┤
│                  Agent Core                       │
│  ┌───────────┐ ┌──────────┐ ┌───────────────┐  │
│  │  Planner  │ │ Executor │ │   Reflector   │  │
│  └───────────┘ └──────────┘ └───────────────┘  │
├─────────────────────────────────────────────────┤
│               LLM Backends                       │
│  ┌────────┐ ┌─────────────┐ ┌──────────────┐   │
│  │ Ollama │ │ HuggingFace │ │    OpenAI    │   │
│  └────────┘ └─────────────┘ └──────────────┘   │
├─────────────────────────────────────────────────┤
│              MCP Client Layer                     │
│         (Connects to Windows-MCP Server)         │
├─────────────────────────────────────────────────┤
│              Windows-MCP Server                   │
│  App | Shell | Click | Type | Screenshot | ...   │
└─────────────────────────────────────────────────┘
```

## How It Works

1. **You speak** — Type a command in natural language
2. **Agent plans** — The AI breaks your request into actionable steps
3. **Agent executes** — Each step is performed via Windows-MCP tools
4. **Agent verifies** — Screenshots/state checks confirm success
5. **Agent adapts** — If something fails, it adjusts and retries
6. **Agent reports** — You get a summary of what was accomplished

## Supported Commands (Examples)

- "Open Notepad and write a poem"
- "Search the web for weather in New York"
- "Create a folder called Projects on my Desktop"
- "Open VS Code and create a new Python file"
- "Take a screenshot and save it"
- "Close all Chrome windows"
- "Find and open the latest file in Downloads"
- "Send an email to..." (with Outlook open)
- "Organize my Desktop files by type"

## License

MIT License — see [LICENSE](LICENSE) for details.
