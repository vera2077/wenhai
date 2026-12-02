"""Crash-safe text writes shared by the authoring tools.

Every output is written to a GUID-suffixed temporary file in the target's own
directory, flushed and fsynced, with a dated backup of any existing target, and
only then atomically moved into place with os.replace(). No tool writes directly
over content.json or an output JSON file.
"""

import os
import shutil
import uuid
from datetime import datetime
from pathlib import Path


def atomic_write_text(path: Path | str, text: str, *, encoding: str = "utf-8") -> Path | None:
    """Atomically write *text* to *path*; return the backup path if one was kept.

    A failure leaves the original target untouched and removes the temp file.
    """
    target = Path(path)
    target.parent.mkdir(parents=True, exist_ok=True)
    token = uuid.uuid4().hex
    stamp = datetime.now().strftime("%Y%m%d-%H%M%S")
    tmp = target.with_name(f"{target.name}.{token}.tmp")
    backup = (
        target.with_name(f"{target.name}.{stamp}-{token}.bak")
        if target.exists()
        else None
    )
    try:
        with tmp.open("w", encoding=encoding, newline="\n") as handle:
            handle.write(text)
            handle.flush()
            os.fsync(handle.fileno())
        if backup is not None:
            shutil.copy2(target, backup)
        os.replace(tmp, target)
    except BaseException:
        try:
            tmp.unlink(missing_ok=True)
        except OSError:
            pass
        raise
    return backup
