import React,{useEffect,useState,useRef} from 'react'
import {createRoot} from 'react-dom/client'
import catalog from '../../shared/actions.json'
import './panel.css'
import './console.css'
import './landscape.css'

const hostSecret=new URLSearchParams(location.hash.slice(1)).get('host')||sessionStorage.getItem('host')
if(hostSecret)sessionStorage.setItem('host',hostSecret)
history.replaceState(null,'',location.pathname)
if('serviceWorker' in navigator)navigator.serviceWorker.register('/sw.js').catch(()=>{})
const actions:Record<string,string[]>=catalog
const danger=['v_self_destruct','v_eject','v_emergency_exit','v_jettison_volatile_cargo']
const pages=['POWER MANAGEMENT','SELF STATUS','FLIGHT','SCANNING','WEAPONS','QUANTUM','INDUSTRY','VITALS','CONTRACT','PERFORMANCE','SYSTEMS']
const cn=['能源管理','舰体状态','飞行仪表','扫描监测','武器与反制','量子导航','工业作业','人物体征','追踪合约','性能监测','系统状态']
const modes=[['PWR','WPN','THR','SHLD','COOL'],['QTM','RADR','PROX','HIT','MISL']]
const status:Record<string,string>={auth:'游戏口令被拒绝',offline:'遥测断开',connecting:'等待游戏',waiting:'等待角色数据',menu:'游戏菜单',stale:'数据停更',demo:'模拟飞行',live:'实时遥测',closed:'桥接已断开'}
const fmt=(v:any,u='',digits=0)=>typeof v==='number'&&isFinite(v)?v.toFixed(digits)+u:'—'
const pct=(v:any)=>typeof v==='number'?fmt(v*100,'%'):'—'
const gauge=(v:any)=>v?.max?pct(v.current/v.max):'—'
const tag=(v:any)=>v?.replace(/^(VEHICLE_COMPONENT_DEPLOYMENT_STATE_|VEHICLE_MASTER_MODE_|ACTOR_OPERATOR_MODE_|DOOR_OPEN_STATE_|QUANTUM_TRAVEL_STATE_|ACTOR_LOCOMOTION_STATE_)/,'')??'—'
const on=(v:any)=>v==null?'—':v?'ON':'OFF'
const dep=(v:any)=>tag(v)==='DEPLOYED'?true:tag(v)==='RETRACTED'?false:null
function Rows({items}:{items:any[][]}){return <div className="rows">{items.map(([k,v],i)=><div key={i}><i>{k}</i><b title={String(v??'')}>{v??'—'}</b></div>)}</div>}
function Screen({data,n}:{data:any,n:number}){
 const f=data.frame,v=f?.vehicle?.state,x=v?.flight?.instruments,w=f?.weapons,a=f?.actor?.state,t=f?.actor?.vitals,c=a?.trackedContract?.details,q=v?.quantumTravel,d=f?.game?.debug,p=v?.power
 const idle=(s:string)=><div className="idle"><span>{s}</span></div>
 if(!f)return idle(status[data.state]||'OFFLINE')
 if(!v&&![7,8,9].includes(n))return idle('NO VEHICLE')
 switch(n){
 case 0:{
 if(data.live)return <Rows items={[[ 'POWER',on(p?.powerplants)],['WEAPONS',on(p?.weapons)],['THRUST',on(p?.engines)],['SHIELD',on(p?.shieldGenerators)]]}/>
 const bars=[p?.weapons?2:0,p?.engines?1:0,p?.shieldGenerators?3:0]
 return <><div className="readings">{[['≋','25.8K','10.8K'],['ϟ','15.2K','7.4K'],['◈','9.0K','0.0']].map(([i,a,b])=><div className="pair" key={i}><i>{i}</i><div><b className="rev">{a}</b>{b}</div></div>)}</div>
 <div className="levels"><div><div className="out">▣ OUTPUT<div><em>{bars.reduce((a,b)=>a+b)}</em>/19</div></div><div className="battery">0 / 0<br/>OFFLINE<br/>▤ BATTERY</div></div>{bars.map((b,i)=><div key={i} className="channel">{[6,5,4,3,2,1].map(j=><span key={j} className={'block '+(j>[4,3,6][i]?'empty':j<=b?'on':'')}/>)}<span className="symbol">{['Ⅲ','»','◉'][i]}</span></div>)}</div></>}
 case 1:return <Rows items={[['HULL',pct(v.health)],['SHIELD',pct(v.shields?.level)],['H₂',pct(x?.hydrogenFuel)],['QUANTUM',pct(x?.quantumFuel)]]}/>
 case 2:return <Rows items={[['VEL',fmt(x?.speed,' m/s')],['R ALT',fmt(x?.radarAltitude,' m')],['HDG',fmt(x?.heading,'°')],['V/S',fmt(x?.verticalSpeedIndicator,' m/s',1)]]}/>
 case 3:return v.shields?.level<.3&&v.shields?.level!=null?idle('SHIELD  '+pct(v.shields.level)):data.live?<Rows items={[['RADAR',on(p?.sensors)],['OPERATOR',tag(a?.operatorMode)],['PING',data.actions.includes('v_invoke_ping')?'READY':'—'],['MODE',tag(v.masterMode?.mode)]]}/>:idle(p?.sensors?'READY TO SCAN':'RADAR OFF')
 case 4:return <Rows items={[['PRESET',w?.presetName],['READY',w?.weapons? w.weapons.filter((i:any)=>i.readyToFire).length+'/'+w.weapons.length:'—'],...['DECOY','NOISE'].map(k=>[k,w?.countermeasures?.find((c:any)=>c.type.endsWith(k))?.amount])]}/>
 case 5:return <Rows items={[['DEST',q?.destination?.displayName],['SPOOL',pct(q?.spoolRatio)],['CAL',pct(q?.calibrationRatio)],['ETA',fmt(q?.etaSeconds,' s')]]}/>
 case 6:return <Rows items={[['MODE',tag(a?.operatorMode)],['SEAT',a?.seatName],['MINING',data.actions.includes('v_set_mining_mode')?'READY':'—'],['SALVAGE',data.actions.includes('v_set_salvage_mode')?'READY':'—']]}/>
 case 7:return <Rows items={[['HEALTH',gauge(t?.health)],['O₂',gauge(t?.oxygen)],['PULSE',fmt(t?.heartRate,' BPM')],['FOOD / H₂O',gauge(t?.hunger)+' / '+gauge(t?.thirst)]]}/>
 case 8:return c?<Rows items={[['TASK',c.title],['FROM',c.giverName],['NEXT',c.currentObjective?.text],['DONE',c.objectivesCompleted+' / '+c.objectivesTotal]]}/>:idle('NO CONTRACT')
 case 9:return <Rows items={[['FPS',fmt(d?.fps)],['SERVER',fmt(d?.server?.fps)],['PING',fmt(d?.network?.pingMs,' ms')],['LOSS',fmt(d?.network?.packetLossPercent,'% ',1)]]}/>
 default:return <Rows items={[['GEAR',tag(v.flight?.state?.gear)],['VTOL',tag(v.flight?.state?.vtol)],['DOORS',tag(v.doors?.openState)],['LIGHT',on(v.lightsEnabled)]]}/>
 }
}
function MenuTitle({step,disabled,children}:{children:React.ReactNode,step:(n:number)=>void,disabled:boolean}){
 const start=useRef<number[]|null>(null)
 function reset(e:React.PointerEvent<HTMLButtonElement>){
  const b=e.currentTarget;start.current=null;b.closest<HTMLElement>('.glass')!.classList.remove('moving')
 }
 return <button className="grip" disabled={disabled} aria-label="左右拖动切换菜单"
 onKeyDown={e=>{if(e.key==='ArrowLeft'||e.key==='ArrowRight'){e.preventDefault();step(e.key==='ArrowLeft'?-1:1)}}}
 onPointerDown={e=>{if(!e.isPrimary||e.button!==0)return;start.current=[e.clientX,e.clientY,e.pointerId];e.currentTarget.setPointerCapture(e.pointerId)}}
 onPointerMove={e=>{const s=start.current;if(!s||e.pointerId!==s[2])return
 const b=e.currentTarget,dx=e.clientX-s[0],w=b.clientWidth*.36
 if(Math.abs(e.clientY-s[1])>Math.max(10,Math.abs(dx)))return reset(e)
 b.closest<HTMLElement>('.glass')!.style.setProperty('--shift',Math.min(w,Math.max(-w,dx))*.35+'px');b.closest<HTMLElement>('.glass')!.classList.toggle('moving',Math.abs(dx)>4)}}
 onPointerCancel={reset} onLostPointerCapture={reset} onPointerUp={e=>{const s=start.current;if(!s||s[2]!==e.pointerId)return;const dx=e.clientX-s[0];reset(e)
 if(!disabled&&Math.abs(dx)>Math.max(16,e.currentTarget.clientWidth*.13)&&Math.abs(dx)>Math.abs(e.clientY-s[1]))step(dx<0?1:-1)}}>{children}</button>
}
function App(){
 const [data,set]=useState<any>({state:'connecting'}),[role,setRole]=useState('guest'),[info,devices]=useState<any>({}),[msg,note]=useState(''),[tab,panel]=useState(''),[code,pin]=useState(''),[name,namer]=useState('便携面板'),[query,filter]=useState(''),[armed,arm]=useState(''),[confirm,ask]=useState(''),[latency,lag]=useState(0)
 const [indices,select]=useState<number[]>(()=>[0,1].map((i)=>Math.min(pages.length-1,Math.max(0,Number(localStorage['screen'+i]??i*3)||0))))
 useEffect(()=>{if(!msg)return;const t=setTimeout(()=>note(''),3600);return()=>clearTimeout(t)},[msg])
 const [favorites,fav]=useState<string[]>(()=>{try{const a=JSON.parse(localStorage.pinned||'[]');return Array.isArray(a)?a.filter(k=>actions[k]&&!danger.includes(k)).slice(0,8):[]}catch{return []}})
 const [editing,edit]=useState(false)
 function pinAction(a:string){
   const next=favorites.includes(a)?favorites.filter(k=>k!==a):[...favorites,a]
   if(next.length>8){note('最多收藏八项');return}
   fav(next);localStorage.pinned=JSON.stringify(next)
 }
 const [brightness,dim]=useState(Number(localStorage.brightness)||100)
 const socket=useRef<WebSocket|null>(null),timer=useRef(0),dialog=useRef<HTMLDialogElement>(null)
 const stamp=useRef(0)
 const send=(op:string,args:any={})=>{if(socket.current?.readyState===1)socket.current.send(JSON.stringify({op,at:stamp.current,...args}));else note('连接已关闭，操作未发送')}
 useEffect(()=>{
 let stopped=false,next=0,heart=0,last=Date.now()
 function connect(){
 const ws=new WebSocket(location.origin.replace(/^http/,'ws')+'/ws');socket.current=ws
 ws.onopen=()=>{last=Date.now();if(hostSecret)send('host',{secret:hostSecret});heart=window.setInterval(()=>{send('ping');if(Date.now()-last>3500)set((d:any)=>d.frame?{state:'stale'}:d)},1000)}
 ws.onmessage=e=>{const m=JSON.parse(e.data)
 if(m.type==='frame'){last=Date.now();stamp.current=m.at;set(m);lag(m.age)}
 if(m.type==='role'){setRole(m.role);if(m.role==='guest'){set({state:'closed'});note('权限已撤销');pin('')}else note('')}
 if(m.type==='devices')devices(m)
 if(m.type==='error')note(m.error)
 if(m.type==='receipt')note(m.outcome+' · '+(actions[m.action]?.[0]||m.action))
 if(m.type==='armed')arm(m.action)}
 ws.onclose=()=>{clearInterval(heart);set({state:'closed'});setRole('guest');devices({});note('连接已中断，远端需重新配对');if(!stopped)next=window.setTimeout(connect,1400)}
 }
 connect()
 return()=>{stopped=true;clearTimeout(next);clearInterval(heart);socket.current?.close()}
 },[])
 const host=role==='host',enabled=!!data.frame&&(host||role==='control'),available:string[]=data.actions||[]
 const frame=data.frame,v=frame?.vehicle?.state,x=v?.flight?.instruments,p=v?.power,gear=dep(v?.flight?.state?.gear),vtol=dep(v?.flight?.state?.vtol),coupled=v?.flight?.settings?.ifcsCoupled?.active
 const low=v?.shields?.level!=null&&v.shields.level<.3
 const issue=(a:string)=>{if(enabled&&available.includes(a))send('act',{action:a,id:crypto.randomUUID(),session:data.session})}
 const close=()=>{clearTimeout(timer.current);if(confirm)send('cancel',{action:confirm,session:data.session});ask('');arm('');dialog.current?.close()}
 useEffect(()=>{close()},[role,data.session])
 useEffect(()=>{if(!confirm)return;const t=setTimeout(close,9500);const abort=()=>{if(document.hidden)close()};window.addEventListener('blur',close);document.addEventListener('visibilitychange',abort);return()=>{clearTimeout(t);window.removeEventListener('blur',close);document.removeEventListener('visibilitychange',abort)}},[confirm])
 const activate=(a:string)=>{if(danger.includes(a)){ask(a);dialog.current?.showModal()}else issue(a)}
 function choose(i:number,n:number){const copy=[...indices];copy[i]=(n+pages.length)%pages.length;select(copy);localStorage['screen'+i]=copy[i]}
 function key(label:string,value:any,yes:string,no:string,toggle=''){
 const specific=value===true?no:value===false?yes:''
 const a=available.includes(specific)?specific:toggle
 return <button key={label} title={actions[a]?.[0]||'不可用'} disabled={!enabled||!available.includes(a)} className={value?'down':''} onClick={()=>activate(a)}>{label}</button>
 }
 const controls=[[key('GEAR',gear,'v_deploy_landing_system','v_retract_landing_system','v_toggle_landing_system'),key('VTOL',vtol,'v_vtol_on','v_vtol_off','v_vtol_toggle'),key('CPLD',coupled,'v_ifcs_vector_decoupling_off','v_ifcs_vector_decoupling_on','v_ifcs_vector_decoupling_toggle')],[key('LIGHT',v?.lightsEnabled,'v_lights_on','v_lights_off','v_lights'),key('DOOR',tag(v?.doors?.openState)==='OPENED'?true:tag(v?.doors?.openState)==='CLOSED'?false:null,'v_open_all_doors','v_close_all_doors','v_toggle_all_doors'),key('ATC',null,'','','v_atc_request')]]
 const lamp=[[p?.powerplants,p?.weapons,p?.engines,p?.shieldGenerators,p?.coolers],[!!v?.quantumTravel,p?.sensors,false,false,false]]
 const pod=(i:number)=>{
 const n=indices[i],step=(d:number)=>choose(i,n+d)
 return <div className="pod"><div className="modes">{modes[i].map((k,j)=>{
 const raw=v?.annunciators?.[k==='QTM'?'qdrv':k.toLowerCase()]||''
 return <button key={k} disabled className={/MAJOR|MINOR/.test(raw)||low&&k==='SHLD'?'warn':!lamp[i][j]&&!raw.endsWith('NOMINAL')?'off':!data.live&&k==='WPN'?'hot':''}>{k}</button>})}</div>
 <div className="case"><div className="rail"><i/><i/><i/><i/></div><div className="glass"><div className="page" key={n}><Screen data={data} n={n}/></div><div className="tabs"><button aria-label="上一页" disabled={!frame} onClick={()=>step(-1)}>‹</button><MenuTitle key={data.session} step={step} disabled={!frame}><b className={i?'':'selected'}>{pages[n]}</b></MenuTitle><button aria-label="下一页" disabled={!frame} onClick={()=>step(1)}>›</button></div></div><div className="keys">{controls[i]}</div></div></div>}
 const toggle=(s:string)=>{edit(false);panel(tab===s?'':s)}
 const grant=(id:string,role:string)=>send('grant',{id,role})
 const connected=host||role==='control'||role==='read'
 return <main><header><div className="line"><img src="/192.png"/><div><strong>FLIGHTPANEL</strong><br/><small>FP–01　/　{v?.name||'FLIGHT SYSTEMS'}</small></div>{connected&&<span className={'badge '+(data.live?'':'sim')}>{data.live?'LIVE':'SIM 模拟'}</span>}</div>
 {connected&&<nav>{[...(host?['设备']:[]),'控制台','设置',...(host&&!data.live?['模拟场景']:[])].map(s=><button key={s} aria-pressed={tab===s} onClick={()=>toggle(s)}>{s}</button>)}</nav>}</header>
 {!connected?<section className="box pairing"><h2>{role==='pending'?'等待电脑端确认':'连接飞行面板'}</h2>{role==='guest'&&<form onSubmit={e=>{e.preventDefault();send('pair',{code,name})}}><p>在电脑端打开「设备」，输入六位一次性配对码。关闭连接后授权失效。</p><div className="wrap"><input aria-label="设备名" value={name} maxLength={30} onChange={e=>namer(e.target.value)}/><input aria-label="配对码" value={code} placeholder="000000" inputMode="numeric" pattern="[0-9]{6}" required onChange={e=>pin(e.target.value)}/><button className="ctl">申请配对</button></div></form>}<p>{msg}</p></section>:<>
 {host&&tab==='设备'&&<section className="box"><h2>设备授权　/　{info.url||'仅本机 · 局域网未开启'}</h2><div className="wrap"><span className="pin">{info.code}</span><span>{info.seconds} s</span><button className="ctl" onClick={()=>send('rotate')}>更换配对码</button></div><p>先确认只读连接，再按需授予控制权。连接断开即失效。</p>
 {info.devices?.map((d:any)=><div key={d.id} className="device line"><span>{d.name}　{d.id}　{d.role}</span><div className="wrap"><button className="ctl" onClick={()=>grant(d.id,d.role==='read'?'control':'read')}>{d.role==='pending'?'允许只读':d.role==='read'?'授予控制':'改为只读'}</button><button className="ctl danger" onClick={()=>grant(d.id,'guest')}>撤销</button></div></div>)}</section>}
 {tab==='设置'&&<section className="box"><h2>本机显示</h2><div className="wrap"><label>背光 {brightness}% <input type="range" min="40" max="110" value={brightness} onChange={e=>{localStorage.brightness=e.target.value;dim(+e.target.value)}}/></label><button className="ctl" onClick={()=>document.fullscreenElement?document.exitFullscreen():document.documentElement.requestFullscreen?.()}>全屏切换</button><button className="ctl" onClick={()=>{select([0,3]);localStorage.screen0=0;localStorage.screen1=3;dim(100);localStorage.brightness=100}}>恢复默认</button></div><p>显示偏好仅保存在当前设备。拖动屏底菜单标题切换菜单，也可点击箭头或使用左右方向键。</p></section>}
 {host&&!data.live&&tab==='模拟场景'&&<section className="box wrap">{Object.entries({flight:'飞行',alert:'护盾告警',foot:'步行',menu:'游戏菜单',offline:'断连'}).map(([scene,s])=><button className="ctl" key={s} onClick={()=>send('scene',{scene})}>{s}</button>)}</section>}
 {tab==='控制台'&&<section className="box"><div className="line"><h2>手动控制　/　{available.length} 项</h2><button className="ctl" onClick={()=>edit(!editing)}>{editing?'保存收藏':'编辑收藏'}</button><input type="search" placeholder="搜索动作" value={query} onChange={e=>filter(e.target.value)}/></div><div className="ctrlGrid">{available.filter(a=>(a+actions[a]?.join(' ')).toLowerCase().includes(query.toLowerCase())).map(a=><button key={a} className={'ctl '+(danger.includes(a)?'danger':'')} disabled={editing?danger.includes(a):!enabled} onClick={()=>editing?pinAction(a):activate(a)}>{favorites.includes(a)?'★ ':''}{actions[a]?.[0]}<small>{actions[a]?.[1]}</small></button>)}</div></section>}
 {favorites.length>0&&<div className="wrap pins">{favorites.map(a=><button className="ctl" key={a} disabled={!editing&&(!enabled||!available.includes(a))} onClick={()=>editing?pinAction(a):activate(a)}>{editing?'× ':'★ '}{actions[a][0]}</button>)}</div>}
 <div className="rotate-hint">请横放手机查看双屏仪表</div><div className="mfd-title">{indices.map((n,i)=><select key={i} aria-label={i?'右屏':'左屏'} value={n} onChange={e=>choose(i,+e.target.value)}>{cn.map((s,j)=><option key={s} value={j}>{i?'R':'L'}　{String(j+1).padStart(2,'0')}　{s}</option>)}</select>)}</div>
 <div className="deck" style={{filter:'brightness('+brightness+'%)'}}><div className="layout">{pod(0)}<div className="center"><img src="/scope.svg" className="radar" style={{visibility:frame?'visible':'hidden'}}/><div className="beam"/><div className="stem"><i className="lens"/><p><label>VEL　 M/S</label><b>{fmt(x?.speed)}</b></p><p><label>RAD ALT　 M</label><b>{fmt(x?.radarAltitude)}</b></p></div><output className={low?'warn':''}>{low?'SHIELD '+pct(v.shields.level):gear==null?'—':gear?'▼ GEAR DOWN':'▲ GEAR UP'}</output></div>{pod(1)}</div></div>
 <div className="status"><span className={low?'warn':''}>{status[data.state]}　/　{host?'主机':role==='read'?'只读':'可控制'}　{low?'护盾警报':''}</span><span>{tag(frame?.actor?.state?.operatorMode)}　·　SEQ {data.seq??'—'}　·　帧龄 {frame?latency+' ms':'—'}</span></div>
 <div role="status" className="notice" data-feedback={!!msg}>{msg||'左右拖动菜单标题切换菜单。下排按键仅在已授权且动作可用时启用。'}</div>
 <div className="help">{Object.values(data.results||{}).slice(-4).map(x=>String(x).replace(/(v_|emote_)\w+/,k=>actions[k]?.[0]||k)).join('　/　')}</div>
 <dialog ref={dialog} onCancel={close}><h2 className="warn">{actions[confirm]?.[0]}　/　危险操作</h2><p>操作可能无法撤销。解锁后持续按住 2 秒，提前松开将取消。</p><div className="wrap">{armed===confirm&&armed?<button className="ctl danger guard" onContextMenu={e=>e.preventDefault()} onPointerDown={e=>{if(e.button!==0||!e.isPrimary)return;clearTimeout(timer.current);timer.current=window.setTimeout(()=>{issue(confirm);ask('');arm('');dialog.current?.close()},2000)}} onPointerLeave={close} onPointerUp={close} onPointerCancel={close} onLostPointerCapture={close}>持续按住 2 秒执行</button>:<button className="ctl danger" onClick={()=>send('arm',{session:data.session,action:confirm})}>解除安全锁</button>}<button className="ctl" onClick={close}>取消</button></div></dialog>
 </>}
 <div className="footer">FLIGHTPANEL　0.1　/　兼容 Star Citizen · 非官方免费工具，与 RSI、CIG 无隶属关系，未获其背书或支持。{connected&&!data.live?' 模拟模式不连接游戏。':''}</div></main>
}
createRoot(document.getElementById('root')!).render(<App/>)
