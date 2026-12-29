// Exercise the real speech handlers with a simulated, asynchronously populated voice list.
const assert = require("node:assert/strict");
const vm = require("node:vm");
const code = require("node:fs").readFileSync(__dirname + "/../Assets/app.js","utf8");
const spoken = [], messages = [], warnings = [];
const local = {lang:"en-GB",localService:true}, remote = {lang:"en-US",localService:false};
const synth = new EventTarget();
let voices = [], line = {textContent:"Texte",dataset:{lang:"fr"}};
Object.assign(synth,{getVoices:()=>voices,cancel(){},speak:item=>spoken.push(item)});
const page = {
  window:{speechSynthesis:synth,chrome:{webview:{postMessage:m=>messages.push(m)}}},
  SpeechSynthesisUtterance:class {constructor(text){this.text=text;}},
  state:{currentPlan:{}},document:{getElementById:id=>id==="step-headline"?line:null},
  setTimeout,clearTimeout,showStatusMessage:text=>warnings.push(text)
};
vm.runInNewContext(code.slice(code.indexOf("const voiceState ="),code.indexOf("function updateStatusbar()")),page);
(async()=>{
  page.speakCurrentStep();
  line = {textContent:"First",dataset:{lang:"en"}};
  page.speakCurrentStep();
  page.onSpeakResult({requestId:messages[0].requestId,ok:false});
  line.textContent="Last";
  page.speakCurrentStep();
  voices=[remote,local];
  synth.dispatchEvent(new Event("voiceschanged"));
  await new Promise(resolve=>setImmediate(resolve));
  assert.deepEqual(spoken.map(s=>s.text),["Last"]);
  assert.equal(spoken[0].voice,local);
  assert.equal(warnings.length,0);
  voices=[remote];
  page.speakCurrentStep();
  assert.equal(spoken.length,1);
  assert.equal(warnings.length,1);
  console.log("Voix locale différée, réponse périmée et voix distante contrôlées.");
})().catch(error=>{console.error(error);process.exitCode=1;});
