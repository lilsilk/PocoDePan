import asyncio
import unittest
from unittest.mock import AsyncMock, patch
import poco_start as p


class RoutingTests(unittest.TestCase):
    def test_commands(self):
        cases = [
            ("Open Brave", "launch", "brave"),
            ("open Blender", "launch", "blender"),
            ("open Microsoft Word", "launch", "Microsoft Word"),
            ("open Paint", "open", "paint"),
            ("open Notepad", "open", "notepad"),
            ("open YouTube", "youtube_open", "youtube"),
            ("describe my screen", "screen", ""),
            ("model a wooden chessboard in Blender", "blender_task", ""),
            ("draw a sunset", "trace_task", ""),
            ("search YouTube for Blender tutorial", "youtube_search", "youtube"),
            ("play El Centenario by Los Tucanes de Tijuana on Spotify", "spotify_play", "spotify"),
            ("play a random song on Spotify", "spotify_play", "spotify"),
            ("pause Spotify", "media", "spotify"),
            ("skip song", "media", "spotify"),
            ("play your favorite youtube video", "play_video", "youtube"),
            ("remember that I like short answers", "remember", ""),
        ]
        for text, mode, app in cases:
            with self.subTest(text=text):
                req = p.route(text)
                self.assertEqual((req.mode, req.app), (mode, app))

    def test_window_commands(self):
        for text, expected in [
            ("make this window fullscreen", "fullscreen"),
            ("make this window smaller", "smaller"),
            ("minimize this window", "minimize"),
            ("close this window", "close_window"),
            ("restore this window", "restore"),
        ]:
            with self.subTest(text=text):
                self.assertEqual(p.window_command(text), expected)

    def test_chat_does_not_run(self):
        self.assertEqual(p.route("/chat open Blender").mode, "chat")
        self.assertEqual(p.route("What is Blender?").mode, "chat")

    def test_spotify_matching(self):
        title, artist = p.spotify_parts("El Centenario by Los Tucanes de Tijuana")
        self.assertTrue(p.spotify_match(title, artist, title, artist))
        self.assertFalse(p.spotify_match(title, "Another artist", title, artist))
        self.assertFalse(p.spotify_match("Another song", artist, title, artist))

    def test_paths_and_actions(self):
        for name in ("../bad.py", "C:\\bad.py", "CON.py", "bad.exe"):
            with self.subTest(name=name), self.assertRaises(p.Problem):
                p.project_path(name)
        self.assertEqual(p.project_path("src/game.cs").as_posix(), "src/game.cs")
        with self.assertRaises(p.Problem):
            p.validate_action({"action":"finish","target":"","content":"","extra":1})

    def test_creative_code(self):
        _, program = p.creative_code(
            "from PIL import Image\nimg=Image.new('RGB',(8,8),'red')", "paint_task")
        self.assertIn("import os", program)
        compile(program, "<test>", "exec")
        with self.assertRaises(p.Problem):
            p.creative_code("import subprocess", "blender_task")
        _, blender = p.creative_code("import bpy\nbpy.ops.mesh.primitive_cube_add()", "blender_task")
        self.assertIn("POCO_REPORT", blender)
        self.assertIn("POCO_PREVIEW", blender)
        compile(blender, "<test>", "exec")


class PlannerTests(unittest.IsolatedAsyncioTestCase):
    async def test_invalid_json_retried_then_valid(self):
        ai = type("Fake", (), {})()
        ai.check = AsyncMock()
        ai.select = AsyncMock()
        ai.api = AsyncMock(side_effect=[
            {"message":{"content":"bad"}},
            {"message":{"content":'{"action":"finish","target":"","content":"done"}'}},
        ])
        result = await p.plan_action(ai, "test", [], "Fast")
        self.assertEqual(result["action"], "finish")
        self.assertEqual(ai.api.await_count, 2)
        self.assertEqual(ai.api.await_args.args[1]["format"], p.SCHEMA)

    async def test_invalid_json_fails(self):
        ai = type("Fake", (), {})()
        ai.check = AsyncMock()
        ai.select = AsyncMock()
        ai.api = AsyncMock(return_value={"message":{"content":"not json"}})
        with self.assertRaises(p.Problem):
            await p.plan_action(ai, "test", [])
        self.assertEqual(ai.api.await_count, 2)


if __name__ == "__main__":
    unittest.main()
