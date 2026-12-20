from pathlib import Path
from websockets.sync.client import connect
import subprocess, os, json, uuid, time
from contextlib import contextmanager,ExitStack
root=Path(__file__).resolve().parents[1]
@contextmanager
def run(*args,**env):
    p=subprocess.Popen(args,stdout=subprocess.PIPE,env={**os.environ,**env},creationflags=getattr(subprocess,'CREATE_NO_WINDOW',0))
    try: yield p.stdout.readline().decode().strip()
    finally: p.terminate();p.wait()
def send(w,op,**kw):
    kw.setdefault("at",int(time.time()*1000))
    w.send(json.dumps(dict(op=op,**kw)))
def wait(w,typ="frame",check=lambda m:True,deadline=7):
    until=time.monotonic()+deadline
    while time.monotonic()<until:
        m=json.loads(w.recv(timeout=deadline))
        if m['type']==typ and check(m):return m
    raise AssertionError(typ+" timed out, last "+str(m)[:160])
def start(stack,live=True,password='fixture'):
    url=stack.enter_context(run(root/'dist/FlightPanel/FlightPanel.exe','--live' if live else '--demo',FP_PORT='4899',FP_GAME='http://127.0.0.1:14942',FP_LAN='',SC_PASSPHRASE=password))
    def peer():return stack.enter_context(connect('ws://127.0.0.1:4899/ws',origin='http://127.0.0.1:4899',proxy=None,close_timeout=.15))
    h=peer()
    send(h,'host',secret=url.split('#host=')[1])
    assert wait(h,'role')['role']=='host'
    return h,peer
def act(w,s,a,id=None):send(w,'act',action=a,session=s,id=id or str(uuid.uuid4()))
up='v_retract_landing_system'
down='v_deploy_landing_system'
with ExitStack() as stack:
    h,peer=start(stack,False)
    device=peer()
    act(device,'bad',up);wait(device,'error')
    code=wait(h,'devices')['code']
    send(device,'pair',code=code,name='test')
    assert wait(device,'role')['role']=='pending'
    again=peer();send(again,'pair',code=code);wait(again,'error')
    did=wait(h,'devices',lambda x:x['devices'])['devices'][0]['id']
    send(h,'grant',id=did,role='read')
    s=wait(device)['session'];act(device,s,up);wait(device,'error')
    send(h,'grant',id=did,role='control');wait(device,'role',lambda x:x['role']=='control')
    send(h,'act',action=up,session=s,at=1,id=str(uuid.uuid4()));wait(h,'error')
    act(h,s,up);time.sleep(.035);act(device,s,down)
    wait(device,'receipt',lambda m:m['action']==down)
    assert wait(h,check=lambda m:m['results'].get('gear','').endswith(down))['frame']['vehicle']['state']['flight']['state']['gear']=='DEPLOYED'
    time.sleep(.12)
    aid=str(uuid.uuid4());act(h,s,up,aid);wait(h,'receipt');act(h,s,up,aid);wait(h,'error')
    send(h,'scene',scene='alert');wait(device,check=lambda m:m['session']!=s);act(device,s,down);wait(device,'error')
    s=wait(h,check=lambda m:m['session']!=s)['session']
    act(h,s,'v_eject');wait(h,'error')
    send(h,'arm',action='v_eject',session=s);wait(h,'armed')
    time.sleep(.1);act(h,s,'v_eject');wait(h,'error')
    send(h,'arm',action='v_eject',session=s);wait(h,'armed')
    time.sleep(1.9);act(h,s,'v_eject');wait(h,'receipt',lambda m:m['action']=='v_eject')
    act(device,s,down)
    send(h,'grant',id=did,role='guest')
    wait(device,'role',lambda m:m['role']=='guest')
    time.sleep(.2);act(device,s,up);wait(device,'error')
    print('SIM OK: unpaired, OTP reuse, read-only, conflict, duplicate, stale session, safety lock, revoke')
with run('dotnet',root/'tests/Rig/bin/Release/net8.0/Rig.dll') as rig:
    assert rig=='fixture'
    with ExitStack() as stack:
        h,_=start(stack,True,'invalid');wait(h,check=lambda m:m['state']=='auth')
    with ExitStack() as stack:
        h,_=start(stack)
        m=wait(h,check=lambda m:up in m['actions']);s=m['session']
        assert 'unlisted' not in m['actions'] and m['frame']['vehicle']['state']['flight']['instruments']['speed']==127
        act(h,s,up);time.sleep(.19);act(h,s,down)
        assert wait(h,'receipt')['action']==down
        wait(h,check=lambda m:m['results'].get('gear','').endswith(down) and m['frame']['vehicle']['state']['flight']['state']['gear'].endswith('DEPLOYED'))
        act(h,s,'v_invoke_ping');wait(h,'receipt')
        wait(h,check=lambda m:m['state']=='stale')
        act(h,s,up);wait(h,'error')
        wait(h,check=lambda m:m['state']=='live' and m['session']!=s)
        print('gRPC OK: auth, data, allowlist, late replies, freeze, session recovery')

