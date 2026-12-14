# Version-only normalization for the exact audited TW03/TW04 binaries.
from pathlib import Path
from hashlib import sha256
import sys
mode, input_path, output_path = sys.argv[1:]
b = bytearray(Path(input_path).read_bytes())
if mode == 'base':
    assert sha256(b).hexdigest() == 'b4bb442c78da3921e77a13379b702b0173b40a19c017bb0ebc108d21d0050770'
    offsets = [1022576,2003059,2003073,2003596,2003604,2003970,2004334,2004474]
    assert [b[i] for i in offsets] == [27,55,55,27,27,55,55,55]
    for i in offsets: b[i] -= 2
    expected = '556351db782b3b1bb950b360fa8b1547e0828671e778a2feeb19e98baf648603'
elif mode == 'release':
    assert sha256(b).hexdigest() == '0b49a12e4eff6f1642ed61486eb728c382b44972a954fea52be9fe1aecc23427'
    offsets = [2003596,2003604,2003970,2004334,2004474]
    assert [b[i] for i in offsets] == [25,25,53,53,53]
    for i in offsets: b[i] += 3
    expected = 'c0ee78551650c67c17818b8d83198a623e7c16278cd612c0bcf69c79781e5e2d'
else:
    raise ValueError(mode)
assert sha256(b).hexdigest() == expected
Path(output_path).write_bytes(b)
print(expected)
