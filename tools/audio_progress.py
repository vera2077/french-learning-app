import glob,json,os,re
refs=set()
for f in glob.glob('content/units/*.json'):
    s=json.dumps(json.load(open(f,encoding='utf-8')))
    refs.update(re.findall(r'media/audio/[A-Za-z0-9._-]+\.mp3',s))
files={('media/audio/'+os.path.basename(x)) for x in glob.glob('content/media/audio/*.mp3')}
missing=sorted(refs-files)
print('refs',len(refs),'files',len(files),'missing',len(missing))
print('\n'.join(missing[:8]))
