"""Executor — executes individual steps using Windows-MCP tools."""

from __future__ import annotations

import json
import logging
from typing import Any

from agent.backends.base import LLMBase
from agent.core.prompts import SYSTEM_PROMPT
from agent.mcp_client.tools import WindowsTools

logger = logging.getLogger(__name__)

TOOL_MAP = {
    "App": "open_app",
    "Shell": "shell",
    "Screenshot": "screenshot",
    "Snapshot": "snapshot",
    "Click": "click",
    "Type": "type_text",
    "Scroll": "scroll",
    "Move": "move",
    "Shortcut": "shortcut",
    "Wait": "wait",
    "Clipboard": "clipboard",
    "Notification": "notification",
    "Scrape": "scrape",
    "Process": "process",
    "FileSystem": "filesystem",
}


class ExecutionResult:
    """Result of executing a single step."""

    def __init__(
        self,
        success: bool,
        action: str,
        result: Any = None,
        error: str = "",
        explanation: str = "",
    ):
        self.success = success
        self.action = action
        self.result = result
        self.error = error
        self.explanation = explanation

    def __repr__(self) -> str:
        status = "OK" if self.success else "FAILED"
        return f"ExecutionResult({status}, action={self.action})"


class Executor:
    """Executes individual actions via Windows-MCP tools, guided by the LLM."""

    def __init__(self, llm: LLMBase, tools: WindowsTools):
        self.llm = llm
        self.tools = tools
        self.action_history: list[dict[str, Any]] = []

    async def execute_step(
        self,
        step: str,
        task: str,
        context: str = "",
    ) -> ExecutionResult:
        """Execute a single step. The LLM decides which tool to call."""
        messages = self._build_messages(step, task, context)
        response = await self.llm.generate(messages, temperature=0.2, max_tokens=512)

        try:
            action_data = self._parse_action(response.content)
        except (json.JSONDecodeError, ValueError) as e:
            return ExecutionResult(
                success=False,
                action="parse_error",
                error=f"Failed to parse LLM response: {e}",
                explanation=response.content[:200],
            )

        action_name = action_data.get("action", "")
        arguments = action_data.get("arguments", {})
        explanation = action_data.get("explanation", "")

        if action_name == "DONE":
            return ExecutionResult(
                success=True,
                action="DONE",
                explanation=explanation,
            )

        if action_name == "PLAN":
            return ExecutionResult(
                success=True,
                action="PLAN",
                result=arguments.get("steps", []),
                explanation=explanation,
            )

        result = await self._call_tool(action_name, arguments)

        self.action_history.append(
            {
                "step": step,
                "action": action_name,
                "arguments": arguments,
                "result": str(result.result)[:500] if result.success else result.error,
                "success": result.success,
            }
        )

        return result

    def _build_messages(self, step: str, task: str, context: str) -> list[dict[str, str]]:
        """Build the message list for the LLM."""
        messages = [{"role": "system", "content": SYSTEM_PROMPT}]

        if context:
            messages.append({"role": "system", "content": f"Current state:\n{context}"})

        # Add recent action history for context
        if self.action_history:
            history_str = "\n".join(
                f"- {h['action']}({h['arguments']}) -> {'OK' if h['success'] else 'FAILED'}"
                for h in self.action_history[-5:]
            )
            messages.append(
                {
                    "role": "system",
                    "content": f"Recent actions:\n{history_str}",
                }
            )

        messages.append(
            {
                "role": "user",
                "content": f"Overall task: {task}\nCurrent step: {step}\n\nDecide the next action.",
            }
        )

        return messages

    def _parse_action(self, content: str) -> dict:
        """Parse action JSON from LLM response."""
        content = content.strip()
        # Handle markdown code blocks
        if "```" in content:
            start = content.find("```")
            end = content.rfind("```")
            if start != end:
                block = content[start:end]
                first_newline = block.find("\n")
                if first_newline != -1:
                    content = block[first_newline + 1 :]

        # Try to find JSON object
        brace_start = content.find("{")
        brace_end = content.rfind("}")
        if brace_start != -1 and brace_end != -1:
            content = content[brace_start : brace_end + 1]

        return json.loads(content)

    async def _call_tool(self, action_name: str, arguments: dict[str, Any]) -> ExecutionResult:
        """Map action name to tool call and execute."""
        method_name = TOOL_MAP.get(action_name)

        if not method_name:
            return ExecutionResult(
                success=False,
                action=action_name,
                error=f"Unknown tool: {action_name}",
            )

        method = getattr(self.tools, method_name, None)
        if not method:
            return ExecutionResult(
                success=False,
                action=action_name,
                error=f"Tool method not found: {method_name}",
            )

        try:
            result = await method(**arguments)
            return ExecutionResult(
                success=True,
                action=action_name,
                result=result,
                explanation=f"Executed {action_name}",
            )
        except Exception as e:
            return ExecutionResult(
                success=False,
                action=action_name,
                error=str(e),
            )
