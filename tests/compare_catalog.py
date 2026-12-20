"""Compare only static action keys with a local StarBox checkout."""
import json
import re
import sys
from pathlib import Path

root = Path(__file__).resolve().parents[1]
upstream = Path(sys.argv[1]) if len(sys.argv) > 1 else root.parent / 'StarBox'
src = (upstream / 'android/java/com/scmfd/app/CockpitView.java').read_text(encoding='utf8')
catalog = set(json.loads((root / 'shared/actions.json').read_text(encoding='utf8')))
rows = set(re.findall(r'\{"([a-z_0-9]+)", "[^"]+", "[^"]+", "[a-z]+", "[01]?"\}', src))
emotes = set(re.findall(r'\{"(emote_\w+)", "[^"]+"\}', src))
internal = {key for key in rows if key.startswith('__')}
for label, items in [('direct', rows-internal), ('emotes', emotes), ('composite', internal)]:
    print(label, len(items & catalog), '/', len(items), 'missing:', sorted(items - catalog))
print("FlightPanel only:", sorted(catalog - rows - emotes))
