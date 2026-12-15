from pathlib import Path
from hashlib import sha256
import struct,sys
b=bytearray(Path(sys.argv[1]).read_bytes());pe=struct.unpack_from('<I',b,0x3c)[0];n=struct.unpack_from('<H',b,pe+6)[0];pos=pe+24+struct.unpack_from('<H',b,pe+20)[0]
regions=[]
for i in range(n):
 p=pos+i*40
 if b[p:p+8].rstrip(b'\0')==b'.rsrc':
  sz,off=struct.unpack_from('<II',b,p+16);regions.append((off,sz))
assert len(regions)==1
start,size=regions[0]; r=bytes(b[start:start+size]);sig=b'\xbd\x04\xef\xfe'; assert r.count(sig)==1
f=start+r.index(sig);assert struct.unpack_from('<IIII',b,f+8)==(65536,65564,65536,65564)
for offset in (f+12,f+20):struct.pack_into('<I',b,offset,65565)
old='1.0.1.28'.encode('utf-16le');new='1.0.1.29'.encode('utf-16le'); assert r.count(old)==3
for i in range(size):
 if r.startswith(old,i):b[start+i:start+i+len(old)]=new
Path(sys.argv[2]).write_bytes(b); print('Release SHA256',sha256(b).hexdigest())
