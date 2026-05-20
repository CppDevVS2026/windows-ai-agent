"""The main Autonomous Agent — orchestrates planning, execution, and reflection."""

from __future__ import annotations

import asyncio
import logging
import time
from typing import Any, Callable

from agent.backends.base import LLMBase
from agent.config import AgentConfig
from agent.core.executor import Executor
from agent.core.planner import Planner
from agent.core.reflector import Reflector
from agent.mcp_client.client import MCPClient
from agent.mcp_client.tools import WindowsTools
from agent.memory.store import MemoryStore

logger = logging.getLogger(__name__)


class TaskResult:
    """Final result of an autonomous task execution."""

    def __init__(
        self,
        success: bool,
        task: str,
        steps_completed: int,
        total_steps: int,
        summary: str,
        duration: float,
        actions_taken: list[dict[str, Any]],
    ):
        self.success = success
        self.task = task
        self.steps_completed = steps_completed
        self.total_steps = total_steps
        self.summary = summary
        self.duration = duration
        self.actions_taken = actions_taken


class AutonomousAgent:
    """The brain of the operation. Takes a command and autonomously executes it."""

    def __init__(
        self,
        config: AgentConfig,
        llm: LLMBase,
        on_status: Callable[[str], None] | None = None,
        on_step: Callable[[int, int, str], None] | None = None,
    ):
        self.config = config
        self.llm = llm
        self.mcp_client = MCPClient(config)
        self.tools = WindowsTools(self.mcp_client, config)
        self.planner = Planner(llm)
        self.executor = Executor(llm, self.tools)
        self.reflector = Reflector(llm)
        self.memory = MemoryStore(config.memory_path)
        self.on_status = on_status or (lambda _: None)
        self.on_step = on_step or (lambda *_: None)
        self._running = False

    async def initialize(self) -> bool:
        """Initialize the agent — connect to MCP server and load memory."""
        self.on_status("Connecting to Windows-MCP server...")
        connected = await self.mcp_client.connect()
        if not connected:
            self.on_status(
                "Warning: Could not connect to MCP server. Running in planning-only mode."
            )
            return False

        await self.memory.load()
        self.on_status(f"Ready! Using {self.llm.name}")
        return True

    async def execute_task(self, task: str) -> TaskResult:
        """Execute a complete task autonomously."""
        self._running = True
        start_time = time.time()
        actions_taken: list[dict[str, Any]] = []

        self.on_status("Thinking...")

        # Step 1: Get relevant context from memory
        context = await self.memory.get_relevant_context(task)

        # Step 2: Create a plan
        self.on_status("Planning...")
        plan = await self.planner.create_plan(task, context)
        total_steps = len(plan)

        self.on_status(f"Plan ready ({total_steps} steps)")
        for i, step in enumerate(plan):
            self.on_step(i + 1, total_steps, step)

        # Step 3: Execute each step
        current_step = 0
        retries = 0

        while current_step < total_steps and self._running:
            if current_step >= self.config.max_steps:
                self.on_status("Maximum steps reached, wrapping up...")
                break

            step_desc = plan[current_step]
            self.on_step(current_step + 1, total_steps, f"Executing: {step_desc}")

            # Execute the step
            result = await self.executor.execute_step(step_desc, task, context)

            actions_taken.append(
                {
                    "step": current_step + 1,
                    "description": step_desc,
                    "action": result.action,
                    "success": result.success,
                    "explanation": result.explanation,
                }
            )

            if result.action == "DONE":
                self.on_status("Task completed!")
                break

            if result.action == "PLAN":
                # Agent wants to re-plan — update the plan
                if result.result:
                    new_steps = result.result
                    plan = plan[:current_step] + new_steps
                    total_steps = len(plan)
                    self.on_status(f"Re-planned ({total_steps} steps total)")
                    continue

            if result.success:
                retries = 0
                current_step += 1

                # Optional: take a verification screenshot
                if self.config.screenshot_after_action and result.action not in (
                    "Screenshot",
                    "Snapshot",
                    "Wait",
                ):
                    await asyncio.sleep(0.5)
            else:
                # Reflection: should we retry or move on?
                retries += 1
                if retries >= self.config.max_retries:
                    self.on_status(f"Step failed after {retries} attempts, moving on...")
                    retries = 0
                    current_step += 1
                else:
                    reflection = await self.reflector.reflect(
                        task=task,
                        plan=plan,
                        current_step=current_step,
                        last_action=result.action,
                        result=result.error or str(result.result),
                    )

                    if reflection.should_retry:
                        self.on_status(f"Retrying... ({reflection.reasoning[:50]})")
                    elif not reflection.should_continue:
                        self.on_status("Agent decided to stop.")
                        break
                    else:
                        current_step += 1
                        retries = 0

        duration = time.time() - start_time
        self._running = False

        # Save to memory
        await self.memory.save_interaction(task, actions_taken, current_step >= total_steps - 1)

        success = current_step >= total_steps - 1 or any(
            a["action"] == "DONE" for a in actions_taken
        )

        summary = self._generate_summary(task, actions_taken, success)

        return TaskResult(
            success=success,
            task=task,
            steps_completed=current_step,
            total_steps=total_steps,
            summary=summary,
            duration=duration,
            actions_taken=actions_taken,
        )

    def _generate_summary(self, task: str, actions: list[dict[str, Any]], success: bool) -> str:
        """Generate a human-friendly summary of what was done."""
        if not actions:
            return "No actions were taken."

        completed = [a for a in actions if a["success"]]
        failed = [a for a in actions if not a["success"]]

        parts = []
        if success:
            parts.append(f"Completed: {task}")
        else:
            parts.append(f"Partially completed: {task}")

        parts.append(f"Actions: {len(completed)} succeeded, {len(failed)} failed")

        # Last meaningful explanation
        for action in reversed(actions):
            if action.get("explanation"):
                parts.append(f"Final: {action['explanation']}")
                break

        return " | ".join(parts)

    async def stop(self):
        """Stop the current task execution."""
        self._running = False

    async def shutdown(self):
        """Cleanly shut down the agent."""
        self._running = False
        await self.memory.save()
        await self.mcp_client.disconnect()
