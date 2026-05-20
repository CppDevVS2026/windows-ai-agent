"""Tool registry — defines all available Windows-MCP tools and their schemas."""

from __future__ import annotations

from dataclasses import dataclass, field


@dataclass
class ToolParameter:
    """Definition of a tool parameter."""

    name: str
    type: str
    description: str
    required: bool = False
    default: str | None = None


@dataclass
class ToolDefinition:
    """Definition of an available tool."""

    name: str
    description: str
    parameters: list[ToolParameter] = field(default_factory=list)


WINDOWS_MCP_TOOLS: list[ToolDefinition] = [
    ToolDefinition(
        name="App",
        description="Open/launch a Windows application by name",
        parameters=[
            ToolParameter("app_name", "string", "Name of the application to open", required=True),
        ],
    ),
    ToolDefinition(
        name="Shell",
        description="Execute a PowerShell command and return output",
        parameters=[
            ToolParameter("command", "string", "PowerShell command to execute", required=True),
            ToolParameter("timeout", "integer", "Timeout in seconds", default="30"),
        ],
    ),
    ToolDefinition(
        name="Screenshot",
        description="Take a screenshot of the current desktop state",
        parameters=[],
    ),
    ToolDefinition(
        name="Snapshot",
        description="Get the UI accessibility tree with element IDs for interaction",
        parameters=[
            ToolParameter("app_name", "string", "Focus on specific app window"),
            ToolParameter(
                "use_dom", "boolean", "Use DOM mode for browser content", default="false"
            ),
        ],
    ),
    ToolDefinition(
        name="Click",
        description="Click on a UI element by ID or screen coordinates",
        parameters=[
            ToolParameter("element_id", "integer", "UI element ID from Snapshot"),
            ToolParameter("x", "integer", "X coordinate on screen"),
            ToolParameter("y", "integer", "Y coordinate on screen"),
            ToolParameter("click_type", "string", "single or double", default="single"),
            ToolParameter("button", "string", "left, right, or middle", default="left"),
        ],
    ),
    ToolDefinition(
        name="Type",
        description="Type text into the focused or specified element",
        parameters=[
            ToolParameter("text", "string", "Text to type", required=True),
            ToolParameter("element_id", "integer", "Target element ID"),
        ],
    ),
    ToolDefinition(
        name="Scroll",
        description="Scroll in a direction",
        parameters=[
            ToolParameter("direction", "string", "up, down, left, or right", required=True),
            ToolParameter("amount", "integer", "Number of scroll clicks", default="3"),
            ToolParameter("element_id", "integer", "Element to scroll within"),
        ],
    ),
    ToolDefinition(
        name="Move",
        description="Move the mouse cursor to a position",
        parameters=[
            ToolParameter("x", "integer", "X coordinate", required=True),
            ToolParameter("y", "integer", "Y coordinate", required=True),
        ],
    ),
    ToolDefinition(
        name="Shortcut",
        description="Press a keyboard shortcut",
        parameters=[
            ToolParameter(
                "keys", "string", "Shortcut keys (e.g., 'ctrl+c', 'alt+tab')", required=True
            ),
        ],
    ),
    ToolDefinition(
        name="Wait",
        description="Wait for a specified duration",
        parameters=[
            ToolParameter("seconds", "number", "Seconds to wait", default="1.0"),
        ],
    ),
    ToolDefinition(
        name="Clipboard",
        description="Get or set Windows clipboard content",
        parameters=[
            ToolParameter("action", "string", "get or set", required=True),
            ToolParameter("text", "string", "Text to set (when action=set)"),
        ],
    ),
    ToolDefinition(
        name="Notification",
        description="Show a Windows toast notification",
        parameters=[
            ToolParameter("title", "string", "Notification title", required=True),
            ToolParameter("message", "string", "Notification message", required=True),
        ],
    ),
    ToolDefinition(
        name="Scrape",
        description="Scrape web page content from the active browser",
        parameters=[
            ToolParameter("url", "string", "URL to navigate to first"),
        ],
    ),
    ToolDefinition(
        name="Process",
        description="List or kill Windows processes",
        parameters=[
            ToolParameter("action", "string", "list or kill", required=True),
            ToolParameter("name", "string", "Process name (for kill)"),
        ],
    ),
    ToolDefinition(
        name="FileSystem",
        description="File system operations (read, write, list, create, delete)",
        parameters=[
            ToolParameter("action", "string", "read, write, list, create, delete", required=True),
            ToolParameter("path", "string", "File or directory path", required=True),
            ToolParameter("content", "string", "Content for write operations"),
        ],
    ),
]


def get_tools_description() -> str:
    """Get a formatted description of all available tools for the LLM."""
    parts = []
    for tool in WINDOWS_MCP_TOOLS:
        params = ", ".join(
            f"{p.name}: {p.type}{'*' if p.required else ''}" for p in tool.parameters
        )
        parts.append(f"- {tool.name}({params}): {tool.description}")
    return "\n".join(parts)
