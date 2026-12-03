/* Playable browser companion for the Unity-ready architecture in Assets/. All content is data-driven. */
(() => {
  'use strict';
  const DOMAINS = ['Cósmico','Vontade','Lógos','Fluxo','Ímpeto','Sopro','Ocaso','Caos'];
  const WHEEL = DOMAINS.map((_, i) => ({ adjacent: [DOMAINS[(i + 1) % 8], DOMAINS[(i + 7) % 8]], opposite: DOMAINS[(i + 4) % 8] }));
  const TIERS = [{max:1,name:'Falha crítica',mult:0},{max:7,name:'Falha',mult:0},{max:12,name:'Parcial',mult:.5},{max:19,name:'Sucesso',mult:1},{max:99,name:'Crítico',mult:1.5}];
  // Aspectos, Caminhos and units are plain content records here; the Unity version uses ScriptableObjects.
  const ASPECTOS = [
    {id:'pulso',name:'Pulso Estelar',branch:'Centelha',domain:'Cósmico',cost:1,range:3,power:8,description:'Um impacto preciso de energia.'},
    {id:'amparo',name:'Amparo',branch:'Órbita',domain:'Vontade',cost:1,range:0,power:-7,description:'Restaura vigor de um aliado.'},
    {id:'passo',name:'Passo Ligeiro',branch:'Nébula',domain:'Fluxo',cost:1,range:0,power:2,description:'Reposicionamento tático.'},
    {id:'lanca',name:'Lança de Lógos',branch:'Centelha',domain:'Lógos',cost:1,range:4,power:10,description:'Um disparo de longo alcance.'},
    {id:'guarda',name:'Guarda Serena',branch:'Órbita',domain:'Vontade',cost:1,range:0,power:0,description:'Postura defensiva.'},
    {id:'ruptura',name:'Ruptura',branch:'Nébula',domain:'Ímpeto',cost:1,range:2,power:12,description:'Golpe de curto alcance.'},
    {id:'eco',name:'Eco Celeste',branch:'Centelha',domain:'Sopro',cost:1,range:3,power:7,description:'Ataque que encontra seu alvo.'},
    {id:'reflexo',name:'Reflexo',branch:'Órbita',domain:'Fluxo',cost:1,range:0,power:0,description:'Ajuste de posição.'},
    {id:'bruma',name:'Bruma',branch:'Nébula',domain:'Ocaso',cost:1,range:0,power:0,description:'Uma pausa para recuperar fôlego.'}
  ];
  const CAMINHOS = [
    {id:'astral',name:'Errante Astral',domain:'Cósmico',stats:{hp:30,def:12,atk:4},icon:'✦',aspects:['pulso','amparo','lanca']},
    {id:'vigia',name:'Vigia do Fluxo',domain:'Fluxo',stats:{hp:35,def:14,atk:3},icon:'◈',aspects:['ruptura','guarda','passo']},
    {id:'oraculo',name:'Oráculo das Ruínas',domain:'Lógos',stats:{hp:26,def:11,atk:3},icon:'⌘',aspects:['eco','reflexo','bruma']}
  ];
  const ENEMIES = [
    {id:'sentinela',name:'Sentinela',domain:'Ocaso',stats:{hp:24,def:11,atk:4},icon:'♟',range:1},
    {id:'predador',name:'Predador',domain:'Ímpeto',stats:{hp:20,def:10,atk:5},icon:'◆',range:1}
  ];
  const MAP = {w:9,h:7};
  const state = {units:[],order:[],turn:0,round:1,mode:'select',selected:null,pendingAspect:null,toastTimer:null,log:[],drag:null,gameOver:false};
  const canvas=document.getElementById('battlefield'), ctx=canvas.getContext('2d');
  let view={tw:62,th:31,ox:0,oy:0,scale:1,dpr:1};
  const byId=id=>state.units.find(u=>u.id===id);
  const living=team=>state.units.filter(u=>u.team===team&&u.hp>0);
  const active=()=>state.order.length?state.order[state.turn%state.order.length]:null;
  const aspectById=id=>ASPECTOS.find(a=>a.id===id);
  const isPlayerTurn=()=>{const u=active();return !!u&&u.team==='ally'&&u.hp>0;};
  function createUnit(data, team, x, y, id, initiative){return {id,name:data.name,path:data.domain,team,x,y,hp:data.stats.hp,maxHp:data.stats.hp,def:data.stats.def,atk:data.stats.atk,icon:data.icon,initiative,aspects:data.aspects||[],range:data.range||1,moveUsed:false,actionUsed:false,guard:false};}
  function reset(){
    state.units=[];let n=0;
    CAMINHOS.forEach((p,i)=>state.units.push(createUnit(p,'ally',1,1+i*2,`hero${i+1}`,15-i)));
    state.units.push(createUnit(ENEMIES[0],'foe',7,1,'enemy1',12));
    state.units.push(createUnit(ENEMIES[1],'foe',7,3,'enemy2',10));
    state.units.push(createUnit(ENEMIES[0],'foe',7,5,'enemy3',8));
    state.order=[...state.units].sort((a,b)=>b.initiative-a.initiative).map(u=>u.id);state.turn=0;state.round=1;state.mode='select';state.selected=null;state.pendingAspect=null;state.gameOver=false;state.log=[];
    addLog('O combate começou. Selecione uma unidade aliada no seu turno.');
    setTimeout(()=>{if(active()?.team==='ally')selectUnit(active().id);},80);renderAll();
  }
  function addLog(text){state.log.unshift(text);state.log=state.log.slice(0,4);renderLog();}
  function showToast(text){const el=document.getElementById('toast');el.textContent=text;el.classList.add('show');clearTimeout(state.toastTimer);state.toastTimer=setTimeout(()=>el.classList.remove('show'),1550);}
  function dist(a,b){return Math.abs(a.x-b.x)+Math.abs(a.y-b.y);}
  function inBounds(x,y){return x>=0&&y>=0&&x<MAP.w&&y<MAP.h;}
  function unitAt(x,y){return state.units.find(u=>u.hp>0&&u.x===x&&u.y===y);}
  function canMoveTo(unit,x,y){return inBounds(x,y)&&!unitAt(x,y)&&Math.abs(unit.x-x)+Math.abs(unit.y-y)<=3;}
  function selectUnit(id){const u=byId(id);if(!u||u.hp<=0)return;state.selected=id;state.mode='select';state.pendingAspect=null;renderAll();}
  function beginMove(){if(!isPlayerTurn()||!state.selected)return;const u=byId(state.selected);if(u.moveUsed){showToast('Movimento já utilizado neste turno.');return;}state.mode='move';state.pendingAspect=null;renderAll();}
  function beginAspect(id){if(!isPlayerTurn()||!state.selected)return;const u=byId(state.selected),a=aspectById(id);if(!a||u.actionUsed)return;
    if(a.id==='amparo'){state.pendingAspect=a;state.mode='targetAlly';showToast('Escolha um aliado para restaurar vigor.');}
    else if(a.power===0){if(a.id==='passo'){if(u.moveUsed){showToast('Movimento já utilizado neste turno.');return;}beginMove();}else{u.actionUsed=true;if(a.id==='guarda')u.guard=true;else if(a.id==='bruma')u.hp=Math.min(u.maxHp,u.hp+4);addLog(`${u.name} utilizou ${a.name}.`);afterAction();}}
    else {state.pendingAspect=a;state.mode='targetEnemy';showToast(`Escolha um inimigo no alcance de ${a.name}.`);}
    renderAll();
  }
  function moveUnit(u,x,y){if(!canMoveTo(u,x,y)){showToast('Casa fora do alcance ou ocupada.');return;}u.x=x;u.y=y;u.moveUsed=true;state.mode='select';addLog(`${u.name} se moveu pelo campo.`);renderAll();}
  function tierFor(total){return TIERS.find(t=>total<=t.max)||TIERS[TIERS.length-1];}
  function resolveAttack(attacker,target,aspect){
    if(target.team===attacker.team)return;
    const range=aspect.range||attacker.range;if(dist(attacker,target)>range){showToast('Alvo fora do alcance.');return;}
    const roll=1+Math.floor(Math.random()*20), total=roll+attacker.atk, tier=tierFor(total-target.def);
    let amount=Math.max(0,Math.round((aspect.power||attacker.atk+4)*tier.mult));
    if(tier.name==='Falha crítica')amount=0;
    target.hp=Math.max(0,target.hp-amount);attacker.actionUsed=true;
    addLog(`${attacker.name}: ${roll} + ${attacker.atk} · ${tier.name}${amount?` · ${amount} dano`:''} em ${target.name}.`);
    showToast(`${tier.name.toUpperCase()}${amount?` · −${amount} PV`:''}`);
    if(target.hp===0)addLog(`${target.name} foi derrotado.`);
    afterAction();
  }
  function useHeal(caster,target,aspect){if(target.team!=='ally'){showToast('Escolha um aliado.');return;}const healed=Math.min(Math.abs(aspect.power),target.maxHp-target.hp);target.hp+=healed;caster.actionUsed=true;addLog(`${caster.name} usou ${aspect.name}: ${target.name} recuperou ${healed} PV.`);showToast(`+${healed} PV`);afterAction();}
  function afterAction(){state.mode='select';state.pendingAspect=null;renderAll();checkEnd();}
  function checkEnd(){if(!living('foe').length){state.gameOver=true;showToast('VITÓRIA · CAMPO DE BATALHA CONCLUÍDO');addLog('Vitória! Todas as unidades inimigas foram derrotadas.');renderAll();return true;}if(!living('ally').length){state.gameOver=true;showToast('DERROTA · REINICIE PARA TENTAR NOVAMENTE');addLog('Derrota. Todas as unidades aliadas foram derrotadas.');renderAll();return true;}return false;}
  function advanceTurn(){if(state.gameOver)return;let loops=0;do{state.turn=(state.turn+1)%state.order.length;if(state.turn===0)state.round++;loops++;}while(byId(active())?.hp<=0&&loops<state.order.length+1);
    const u=byId(active());if(!u||state.gameOver)return;u.moveUsed=false;u.actionUsed=false;u.guard=false;state.selected=u.team==='ally'?u.id:null;state.mode='select';state.pendingAspect=null;renderAll();
    if(u.team==='foe')setTimeout(()=>enemyTurn(u.id),500);else showToast(`TURNO DE ${u.name.toUpperCase()}`);
  }
  function endTurn(){if(!isPlayerTurn())return;advanceTurn();}
  function enemyTurn(id){const enemy=byId(id);if(!enemy||enemy.hp<=0||state.gameOver)return;const targets=living('ally');if(!targets.length){checkEnd();return;}
    targets.sort((a,b)=>dist(enemy,a)-dist(enemy,b));let target=targets[0];
    if(dist(enemy,target)>enemy.range){const candidates=[];for(let x=0;x<MAP.w;x++)for(let y=0;y<MAP.h;y++)if(canMoveTo(enemy,x,y)&&dist({x,y},target)<dist(enemy,target))candidates.push({x,y,d:dist({x,y},target)});candidates.sort((a,b)=>a.d-b.d);if(candidates.length){enemy.x=candidates[0].x;enemy.y=candidates[0].y;addLog(`${enemy.name} avança em direção a ${target.name}.`);}}
    target= living('ally').sort((a,b)=>dist(enemy,a)-dist(enemy,b))[0];if(dist(enemy,target)<=enemy.range){const roll=1+Math.floor(Math.random()*20),total=roll+enemy.atk,tier=tierFor(total-target.def);const dmg=Math.max(0,Math.round(enemy.atk*tier.mult));target.hp=Math.max(0,target.hp-dmg);addLog(`${enemy.name}: ${tier.name}${dmg?` · ${dmg} dano`:''} em ${target.name}.`);showToast(`${tier.name.toUpperCase()}${dmg?` · −${dmg} PV`:''}`);if(target.hp===0)addLog(`${target.name} foi derrotado.`);}
    if(checkEnd())return;setTimeout(advanceTurn,650);
  }
  function resize(){const rect=canvas.getBoundingClientRect();view.dpr=Math.min(window.devicePixelRatio||1,2);canvas.width=Math.floor(rect.width*view.dpr);canvas.height=Math.floor(rect.height*view.dpr);ctx.setTransform(view.dpr,0,0,view.dpr,0,0);const short=Math.min(rect.width/(MAP.w+MAP.h)*1.15,rect.height/(MAP.w+MAP.h)*1.42);view.tw=Math.max(40,short*1.72);view.th=view.tw*.51;view.scale=1;view.ox=rect.width/2;view.oy=rect.height*.49;draw();}
  function point(x,y){return {x:view.ox+(x-y)*view.tw/2,y:view.oy+(x+y-MAP.w+MAP.h-2)*view.th/2};}
  function tileFrom(px,py){const dx=(px-view.ox)/(view.tw/2),dy=(py-view.oy)/(view.th/2);const x=Math.round((dx+dy+MAP.w-MAP.h+2)/2),y=Math.round((dy-dx+MAP.w-MAP.h+2)/2);return {x,y};}
  function poly(points,fill,stroke,lineWidth=1){ctx.beginPath();points.forEach((p,i)=>i?ctx.lineTo(p.x,p.y):ctx.moveTo(p.x,p.y));ctx.closePath();if(fill){ctx.fillStyle=fill;ctx.fill();}if(stroke){ctx.strokeStyle=stroke;ctx.lineWidth=lineWidth;ctx.stroke();}}
  function diamond(x,y,fill,stroke){const p=point(x,y);poly([{x:p.x,y:p.y-view.th/2},{x:p.x+view.tw/2,y:p.y},{x:p.x,y:p.y+view.th/2},{x:p.x-view.tw/2,y:p.y}],fill,stroke,1);}
  function drawTerrain(){
    const moveUnitObj=state.mode==='move'?byId(state.selected):null;
    for(let s=0;s<MAP.w+MAP.h-1;s++)for(let x=0;x<MAP.w;x++){const y=s-x;if(!inBounds(x,y))continue;
      let color=(x+y)%2?'#34483f':'#394c42';let stroke='#a9bc9c10';
      if((x===4&&y===2)||(x===5&&y===3)||(x===3&&y===4)){color='#55594a';stroke='#e2d4a019';}
      if(moveUnitObj&&canMoveTo(moveUnitObj,x,y)){color='#629b8a';stroke='#b9eed799';}
      if(state.mode==='targetEnemy'&&state.pendingAspect){const target=byId(state.selected);if(target&&dist(target,{x,y})<=state.pendingAspect.range){color='#6a5550';stroke='#f2b29a99';}}
      if(state.mode==='targetAlly'&&state.pendingAspect){const target=byId(state.selected);if(target&&dist(target,{x,y})<=1){color='#54716d';stroke='#9ee5ca99';}}
      const p=point(x,y);poly([{x:p.x,y:p.y-view.th/2},{x:p.x+view.tw/2,y:p.y},{x:p.x,y:p.y+view.th/2},{x:p.x-view.tw/2,y:p.y}],color,stroke,1);
      if((x*7+y*13)%17===2){ctx.fillStyle='#b9c9a313';ctx.beginPath();ctx.ellipse(p.x-5,p.y-2,2,1,0,0,Math.PI*2);ctx.fill();}
    }
  }
  function drawProp(x,y,type){const p=point(x,y);ctx.save();ctx.translate(p.x,p.y);ctx.fillStyle='#0c13138a';ctx.beginPath();ctx.ellipse(3,5,view.tw*.28,view.th*.18,0,0,Math.PI*2);ctx.fill();
    if(type==='pillar'){ctx.fillStyle='#777669';ctx.beginPath();ctx.moveTo(-8,-4);ctx.lineTo(-7,-27);ctx.lineTo(4,-31);ctx.lineTo(9,-25);ctx.lineTo(8,-2);ctx.closePath();ctx.fill();ctx.fillStyle='#a39d84';ctx.beginPath();ctx.moveTo(-7,-27);ctx.lineTo(1,-34);ctx.lineTo(11,-28);ctx.lineTo(4,-22);ctx.closePath();ctx.fill();ctx.fillStyle='#625f54';ctx.fillRect(-6,-4,14,4);}
    else{ctx.fillStyle='#65735a';ctx.beginPath();ctx.arc(0,-9,9,0,Math.PI*2);ctx.fill();ctx.fillStyle='#475943';ctx.beginPath();ctx.arc(-5,-13,6,0,Math.PI*2);ctx.fill();ctx.fillStyle='#746a52';ctx.fillRect(-2,-6,4,9);}ctx.restore();}
  function drawUnit(u){const p=point(u.x,u.y);const selected=u.id===state.selected;ctx.save();ctx.translate(p.x,p.y);ctx.globalAlpha=u.hp<=0?.2:1;
    ctx.fillStyle='#0c1114a8';ctx.beginPath();ctx.ellipse(0,3,view.tw*.2,view.th*.19,0,0,Math.PI*2);ctx.fill();
    if(selected){ctx.strokeStyle=u.team==='ally'?'#f0cb78':'#ee9384';ctx.lineWidth=2;ctx.beginPath();ctx.ellipse(0,0,view.tw*.26,view.th*.25,0,0,Math.PI*2);ctx.stroke();}
    const body=u.team==='ally'?'#4b8790':'#a65e58',light=u.team==='ally'?'#83c8ba':'#db8a76';
    ctx.fillStyle=body;ctx.beginPath();ctx.moveTo(-7,-4);ctx.lineTo(-7,-19);ctx.lineTo(-4,-24);ctx.lineTo(4,-24);ctx.lineTo(8,-18);ctx.lineTo(7,-4);ctx.closePath();ctx.fill();
    ctx.fillStyle=light;ctx.beginPath();ctx.arc(0,-28,6,0,Math.PI*2);ctx.fill();
    ctx.strokeStyle=body;ctx.lineWidth=4;ctx.lineCap='round';ctx.beginPath();ctx.moveTo(-5,-19);ctx.lineTo(-10,-10);ctx.moveTo(5,-19);ctx.lineTo(10,-11);ctx.moveTo(-3,-5);ctx.lineTo(-5,0);ctx.moveTo(4,-5);ctx.lineTo(7,0);ctx.stroke();
    ctx.fillStyle='#e7e4d7';ctx.font='bold 11px Manrope, sans-serif';ctx.textAlign='center';ctx.textBaseline='middle';ctx.fillText(u.icon,0,-28);
    const bw=32,bh=3;ctx.fillStyle='#1a2022';ctx.fillRect(-bw/2,-38,bw,bh);ctx.fillStyle=u.team==='ally'?'#79cfc1':'#df8277';ctx.fillRect(-bw/2,-38,bw*Math.max(0,u.hp/u.maxHp),bh);
    ctx.font='9px DM Mono, monospace';ctx.fillStyle='#e2e8e4';ctx.fillText(u.name,0,10);ctx.restore();}
  function draw(){const rect=canvas.getBoundingClientRect();ctx.clearRect(0,0,rect.width,rect.height);const gradient=ctx.createLinearGradient(0,0,0,rect.height);gradient.addColorStop(0,'#1b2b2c');gradient.addColorStop(1,'#182326');ctx.fillStyle=gradient;ctx.fillRect(0,0,rect.width,rect.height);
    // Low-contrast atmospheric lights keep the placeholder field legible on mobile.
    const glow=ctx.createRadialGradient(rect.width*.55,rect.height*.42,20,rect.width*.55,rect.height*.42,rect.width*.6);glow.addColorStop(0,'#819d7322');glow.addColorStop(1,'#18232600');ctx.fillStyle=glow;ctx.fillRect(0,0,rect.width,rect.height);
    drawTerrain();for(const [x,y,t] of [[4,2,'pillar'],[5,3,'pillar'],[3,4,'tree'],[6,1,'tree']])drawProp(x,y,t);
    for(let s=0;s<MAP.w+MAP.h-1;s++)for(let x=0;x<MAP.w;x++){const y=s-x;if(!inBounds(x,y))continue;const u=unitAt(x,y);if(u)drawUnit(u);}
  }
  function onCanvasClick(e){if(state.drag?.moved)return;const rect=canvas.getBoundingClientRect(),tile=tileFrom(e.clientX-rect.left,e.clientY-rect.top);if(!inBounds(tile.x,tile.y))return;const hit=unitAt(tile.x,tile.y),current=byId(state.selected);
    if(state.mode==='move'&&current){moveUnit(current,tile.x,tile.y);return;}
    if(state.mode==='targetEnemy'&&hit){if(!current||!state.pendingAspect)return;resolveAttack(current,hit,state.pendingAspect);return;}
    if(state.mode==='targetAlly'&&hit){if(!current||!state.pendingAspect)return;useHeal(current,hit,state.pendingAspect);return;}
    if(hit){if(hit.team==='ally'){if(isPlayerTurn()&&active()?.id===hit.id||state.gameOver)selectUnit(hit.id);else showToast('Aguarde o turno desta unidade.');}
      else if(isPlayerTurn()&&current&&!current.actionUsed){const defaultAspect=aspectById(current.aspects[0]);if(defaultAspect)resolveAttack(current,hit,defaultAspect);else showToast('Escolha um Aspecto disponível.');}
      else if(!isPlayerTurn())showToast('Aguarde o próximo turno aliado.');}
  }
  canvas.addEventListener('pointerdown',e=>{state.drag={x:e.clientX,y:e.clientY,moved:false};});
  canvas.addEventListener('pointermove',e=>{if(state.drag&&Math.hypot(e.clientX-state.drag.x,e.clientY-state.drag.y)>8)state.drag.moved=true;});
  canvas.addEventListener('pointerup',e=>{if(!state.drag?.moved)onCanvasClick(e);state.drag=null;});
  function renderRoster(){const list=document.getElementById('turnOrder');list.innerHTML='';state.order.forEach((id,index)=>{const u=byId(id);if(!u)return;const card=document.createElement('div');card.className=`turn-card ${u.team==='foe'?'foe':''} ${u.hp<=0?'dead':''} ${index===state.turn?'active':''}`;card.innerHTML=`<div class="portrait ${u.team==='foe'?'foe':''}">${u.icon}</div><div class="turn-info"><div class="turn-name">${u.name}</div><div class="turn-sub">${u.team==='ally'?'ALIADO':'INIMIGO'} · ${u.path}</div><div class="mini-bar"><i style="width:${Math.max(0,u.hp/u.maxHp*100)}%"></i></div></div><div class="turn-hp">${u.hp}/${u.maxHp}</div>`;card.addEventListener('click',()=>{if(u.team==='ally'&&isPlayerTurn()&&active()?.id===id)selectUnit(id);});list.append(card);});
    document.getElementById('round').textContent=String(state.round).padStart(2,'0');document.getElementById('turnCount').textContent=`${String(state.turn+1).padStart(2,'0')} / ${String(state.order.length).padStart(2,'0')}`;}
  function renderDetail(){const panel=document.getElementById('detailPanel'),u=byId(state.selected);if(!u||u.hp<=0){panel.innerHTML='<div class="detail-empty"><div class="empty-star">✧</div><strong>Campo em observação</strong><span>Selecione um aliado no seu turno para consultar suas ações.</span></div>';return;}
    const isAlly=u.team==='ally',turn=isPlayerTurn()&&active()?.id===u.id;
    let html=`<div class="detail-head"><div class="detail-portrait ${isAlly?'':'foe'}">${u.icon}</div><div><div class="detail-title">${u.name}</div><div class="detail-path ${isAlly?'':'foe'}">${isAlly?'CAMINHO':'UNIDADE INIMIGA'} · ${u.path.toUpperCase()}</div></div></div><div class="stats"><div class="stat"><label>DEFESA</label><strong>${u.def}</strong></div><div class="stat"><label>ATAQUE</label><strong>+${u.atk}</strong></div></div><div class="health-row"><span>VIGOR</span><span>${u.hp} / ${u.maxHp} PV</span></div><div class="hp-bar"><i style="width:${Math.max(0,u.hp/u.maxHp*100)}%;background:${isAlly?'var(--teal)':'var(--red)'}"></i></div>`;
    if(isAlly){html+=`<div class="section-title">AÇÕES DE TURNO <span style="color:#71818a">· ${turn?(2-(u.moveUsed?1:0)-(u.actionUsed?1:0)):'AGUARDE'}</span></div><div class="action-row"><button class="action-button ${state.mode==='move'?'selected':''}" id="moveAction" ${!turn||u.moveUsed?'disabled':''}>⌖ &nbsp; Mover<span class="action-label">ALCANCE 3 · ${u.moveUsed?'USADO':'1 PONTO'}</span></button><button class="action-button" id="basicAction" ${!turn||u.actionUsed?'disabled':''}>⚔ &nbsp; Ataque<span class="action-label">BÁSICO · ALCANCE ${u.range}</span></button></div><div class="section-title">ASPECTOS DISPONÍVEIS</div><div class="aspect-list">`;
      u.aspects.forEach(id=>{const a=aspectById(id);if(!a)return;html+=`<button class="aspect-button" data-aspect="${a.id}" ${!turn||u.actionUsed?'disabled':''}>${a.name}<span class="aspect-sub"><span>${a.branch.toUpperCase()} · ${a.domain.toUpperCase()}</span><em>${a.range?'ALCANCE '+a.range:'SUPORTE'}</em></span></button>`;});
      html+='</div>';if(turn)html+=`<button class="end-button" id="endAction">ENCERRAR TURNO &nbsp; →</button>`;
    }else html+=`<div class="section-title">COMPORTAMENTO</div><div class="enemy-note">Avança em direção ao aliado mais próximo e ataca quando está ao alcance.</div>`;
    panel.innerHTML=html;
    panel.querySelector('#moveAction')?.addEventListener('click',beginMove);
    panel.querySelector('#endAction')?.addEventListener('click',endTurn);
    panel.querySelector('#basicAction')?.addEventListener('click',()=>{if(!turn||u.actionUsed)return;const basic={id:'basic',name:'Ataque',branch:'',domain:u.path,cost:1,range:u.range,power:u.atk+4};state.pendingAspect=basic;state.mode='targetEnemy';showToast('Escolha um inimigo no alcance.');renderAll();});
    panel.querySelectorAll('[data-aspect]').forEach(button=>button.addEventListener('click',()=>beginAspect(button.dataset.aspect)));
  }
  function renderLog(){const el=document.getElementById('combatLog');el.innerHTML=state.log.map((line,i)=>`<span class="log-item">${i===0?'✦ &nbsp;':''}${line}</span>`).join('');}
  function renderAll(){renderRoster();renderDetail();draw();}
  document.getElementById('restartBtn').addEventListener('click',reset);
  document.getElementById('helpBtn').addEventListener('click',()=>document.getElementById('helpModal').classList.remove('hidden'));
  document.getElementById('closeHelp').addEventListener('click',()=>document.getElementById('helpModal').classList.add('hidden'));
  document.getElementById('gotIt').addEventListener('click',()=>document.getElementById('helpModal').classList.add('hidden'));
  window.addEventListener('resize',resize);
  resize();reset();
})();
