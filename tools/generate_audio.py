"""Generate MP3 narration for all bundled lessons.

English explanation blocks use an en-US voice; Chinese text uses a zh-CN voice.
Existing non-empty files are skipped, so re-running is safe. Requests are
bounded and retried because the full exam-aligned curriculum needs thousands of
clips. A fixed pool of MAX_PARALLEL workers drains a queue, so concurrency stays
bounded instead of creating one coroutine per clip up front.
"""

import asyncio
import json
import random
import re
import sys
import uuid
from collections import Counter
from pathlib import Path

import edge_tts

ROOT = Path(__file__).resolve().parents[1]
CONTENT = ROOT / "src" / "ChineseLearningApp" / "Assets" / "Content" / "content.json"
AUDIO = ROOT / "src" / "ChineseLearningApp" / "Assets" / "Audio"

ZH_VOICE = "zh-CN-XiaoxiaoNeural"
EN_VOICE = "en-US-AriaNeural"
MAX_PARALLEL = 16
RETRIES = 4

_AUDIO_NAME_RE = re.compile(r"^[A-Za-z0-9_-]+\.mp3$")


def validate_audio_name(name: str) -> str:
    """Return *name* if it is a bare, safe .mp3 filename, else exit."""
    if (
        not isinstance(name, str)
        or _AUDIO_NAME_RE.fullmatch(name) is None
        or ".." in name
        or "/" in name
        or "\\" in name
        or Path(name).is_absolute()
    ):
        raise SystemExit(f"Invalid audio filename: {name!r}")
    return name


_progress_lock = asyncio.Lock()
_progress = {"done": 0}


async def synthesize(text: str, voice: str, output: Path) -> str:
    if output.exists() and output.stat().st_size > 0:
        return "existing"

    # Unique temp name per request so concurrent/duplicate attempts can never
    # clobber one another (or a leftover from a previous failed run).
    tmp = output.with_name(f"{output.name}.{uuid.uuid4().hex}.tmp")
    for attempt in range(1, RETRIES + 1):
        try:
            await edge_tts.Communicate(text, voice).save(str(tmp))
            if not tmp.exists() or tmp.stat().st_size == 0:
                raise RuntimeError("empty audio response")
            tmp.replace(output)
            result = "created"
            break
        except Exception as exc:  # network/service failures are retryable
            if tmp.exists():
                tmp.unlink()
            if attempt == RETRIES:
                print(f"FAILED {output.name}: {exc}", flush=True)
                result = "failed"
                break
            await asyncio.sleep(min(2**attempt + random.random(), 10))
    # Ensure no partial temp file survives a failed/cancelled attempt.
    if result != "created" and tmp.exists():
        tmp.unlink()

    async with _progress_lock:
        _progress["done"] += 1
        done = _progress["done"]
    if done % 100 == 0:
        print(f"progress: {done} files processed", flush=True)
    return result


def collect_tasks(data: dict) -> list[tuple[str, str, Path]]:
    tasks: list[tuple[str, str, Path]] = []
    for level in data["levels"]:
        for unit in level["units"]:
            for lesson in unit["lessons"]:
                for block in lesson["lecture"]:
                    voice = ZH_VOICE if block["language"] == "zh" else EN_VOICE
                    # English blocks can carry a "say" respelling so the en-US
                    # voice doesn't read romanized pinyin as English letters.
                    spoken = block.get("say", block["text"])
                    tasks.append((spoken, voice, AUDIO / validate_audio_name(block["audio"])))
                for item in lesson["vocabulary"] + lesson["sentences"]:
                    tasks.append((item["hanzi"], ZH_VOICE, AUDIO / validate_audio_name(item["audio"])))
    return tasks


async def run_workers(tasks: list[tuple[str, str, Path]]) -> list[str]:
    """Drain *tasks* with a bounded pool; never create a coroutine per clip."""
    queue: asyncio.Queue[tuple[str, str, Path]] = asyncio.Queue()
    for task in tasks:
        queue.put_nowait(task)

    results: list[str] = []
    results_lock = asyncio.Lock()

    async def worker() -> None:
        while True:
            try:
                text, voice, output = queue.get_nowait()
            except asyncio.QueueEmpty:
                return
            try:
                result = await synthesize(text, voice, output)
                async with results_lock:
                    results.append(result)
            finally:
                queue.task_done()

    worker_count = min(MAX_PARALLEL, len(tasks)) or 1
    await asyncio.gather(*(worker() for _ in range(worker_count)))
    return results


async def main() -> None:
    AUDIO.mkdir(parents=True, exist_ok=True)
    data = json.loads(CONTENT.read_text(encoding="utf-8"))
    tasks = collect_tasks(data)
    names = [t[2].name for t in tasks]
    counts = Counter(names)
    if len(counts) != len(names):
        duplicates = sorted(name for name, count in counts.items() if count > 1)
        raise SystemExit(f"Duplicate audio filenames in content: {duplicates[:10]}")

    print(f"Total narration files: {len(tasks)}", flush=True)
    results = await run_workers(tasks)
    created = results.count("created")
    existing = results.count("existing")
    failed = results.count("failed")
    print(
        f"Generated {created} files; {existing} already existed; {failed} failed.",
        flush=True,
    )
    if failed:
        sys.exit(1)


if __name__ == "__main__":
    asyncio.run(main())
