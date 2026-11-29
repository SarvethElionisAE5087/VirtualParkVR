"""Preserve all authoring files before the living-park extension."""
from pathlib import Path
import serenity_snapshot

serenity_snapshot.DEST = Path(__file__).resolve().parents[1] / 'Backups/SerenityPeaks-20261013-Phase3'
if __name__ == '__main__':
    serenity_snapshot.main()
