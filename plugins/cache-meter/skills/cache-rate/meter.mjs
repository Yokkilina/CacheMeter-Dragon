import fs from 'node:fs'
import path from 'node:path'
import os from 'node:os'
import {parseArgs} from 'node:util'

const {values: options} = parseArgs({options:{
  panel:{type:'boolean'}, recent:{type:'boolean'}, id:{type:'string'}, watch:{type:'boolean'}
}})
const root = path.join(process.env.CODEX_HOME || path.join(os.homedir(),'.codex'),'sessions')
const id = options.id ?? (options.recent ? '' : process.env.CODEX_THREAD_ID)
const validId = /^[a-f0-9]{8}(-[a-f0-9]{4}){3}-[a-f0-9]{12}$/i
if (id !== undefined && (id || options.id !== undefined) && !validId.test(id)) throw Error('会话 ID 应为 UUID')

function* files(dir){
  for(const e of fs.readdirSync(dir,{withFileTypes:true})){
    const file=path.join(dir,e.name)
    if(e.isDirectory()) yield* files(file)
    else if(e.isFile() && /^rollout-.*\.jsonl$/.test(e.name)){
      const session=e.name.match(/[a-f0-9]{8}(?:-[a-f0-9]{4}){3}-[a-f0-9]{12}/i)?.[0]
      if(session && validId.test(session) && (!id || session.toLowerCase()===id.toLowerCase()))
        yield {file,session,time:fs.statSync(file).mtimeMs}
    }
  }
}

// Read backwards in blocks. Keep split UTF-8 lines as bytes until complete.
function latest(file){
  const fd=fs.openSync(file,'r')
  try{
    let end=fs.fstatSync(fd).size, tail=Buffer.alloc(0)
    while(end){
      const size=Math.min(end,65536)
      end-=size
      const block=Buffer.alloc(size)
      fs.readSync(fd,block,0,size,end)
      const buf=Buffer.concat([block,tail])
      let right=buf.length
      while(right>0){
        const i=buf.lastIndexOf(10,right-1)
        if(i<0 && end) break
        const line=buf.subarray(i+1,right)
        right=i
        if(!line.includes('"token_count"')) continue
        let row
        try { row=JSON.parse(line.toString()) } catch { continue }
        if(row.type==='event_msg' && row.payload?.type==='token_count' && row.payload.info?.total_token_usage)
          return {info:row.payload.info, timestamp:row.timestamp}
      }
      tail=buf.subarray(0,Math.max(0,right))
    }
  } finally {fs.closeSync(fd)}
}

function summary(u){
  const n=u?.input_tokens, c=u?.cached_input_tokens
  if(!Number.isSafeInteger(n)||!Number.isSafeInteger(c)||c<0||n<c||!n) return '暂无有效统计'
  const fmt=x=>x.toLocaleString('en-US')
  return (100*c/n).toFixed(2)+'%    输入 '+fmt(n)+'    命中 '+fmt(c)+'    未命中 '+fmt(n-c)
}

function show(){
  if(options.watch) console.clear()
  if(!options.panel) console.log('Codex 提示词缓存  ·  '+(options.recent?'最近活跃会话':id?(options.id?'指定会话':'当前会话'):'最近活跃会话（未检测到当前会话 ID）'))
  const list=[...files(root)].sort((a,b)=>b.time-a.time)
  if(!list.length) return console.log('未找到对应的本地会话日志。')
  for(const {file,session} of list.slice(0,options.recent?10:1)){
    const data=latest(file)
    if(options.panel){
      const rate=u=>summary(u).split('    ')[0]
      const u=data?.info.total_token_usage
      console.log('提示词缓存   累计 '+rate(u)+'   上次 '+rate(data?.info.last_token_usage))
      if(u) console.log('命中 '+(u.cached_input_tokens??'--')+' / 输入 '+u.input_tokens+' tokens')
      console.log('会话 '+session.slice(0,8)+'   '+(data?.timestamp?new Date(data.timestamp).toLocaleTimeString('zh-CN'):'等待统计')+'   Ctrl+C 退出')
      return
    }
    console.log('\n'+session+'  '+(data?.timestamp?new Date(data.timestamp).toLocaleString('zh-CN'):''))
    console.log('累计  '+summary(data?.info.total_token_usage))
    console.log('上次  '+summary(data?.info.last_token_usage))
  }
}
function run(){
  try {show()} catch(e){console.error('读取本地会话失败',e.code||e.message);if(!options.watch)process.exitCode=1}
}
run()
if(options.watch) setInterval(run,options.panel?2000:5000)


