from pathlib import Path
import collections, struct, re, zlib
seen=set()
categories=collections.Counter()
for i,line in enumerate(Path('ru.tsv').read_text(encoding='utf-8-sig').splitlines(),1):
    key,value,category,mode,source=line.split('\t')
    assert re.fullmatch('[a-f0-9]{16}:[1-9][0-9]*:[a-f0-9]{16}',key),i
    digest=key.split(':')[2]
    assert digest not in seen and value.strip() and mode in ('F','E'),i
    assert not re.search(r'[^\x20-\x7eА-Яа-яЁё«»—…]',value),i
    seen.add(digest)
    categories[category]+=1
assert len(seen)>=13098 and categories['items']==278 and categories['places']==225
print(len(seen),'keys',categories)
files=list(Path('help').glob('*.png'))
assert len(files)==9
for file in files:
    b=file.read_bytes()
    assert b.startswith(b'\x89PNG\r\n\x1a\n')
    w,h=struct.unpack('>II',b[16:24])
    size=(2560,1440)
    if file.name.startswith('BBRU_Atlas'):
        size=(256,256) if '128' in file.name else (2048,2048)
    assert (w,h)==size,file
    i=8
    while i<len(b):
        n=int.from_bytes(b[i:i+4],'big')
        end=i+8+n
        assert zlib.crc32(b[i+4:end])==int.from_bytes(b[end:end+4],'big'),file
        i=end+4
    assert i==len(b) and b[-8:-4]==b'IEND'
    print(file,w,h)
