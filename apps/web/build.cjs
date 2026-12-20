const fs=require('fs'),crypto=require('crypto'),out='../../services/bridge/wwwroot';
fs.cpSync('public',out,{recursive:true})
require('esbuild').buildSync({entryPoints:['main.tsx'],bundle:true,minify:true,legalComments:'eof',outfile:out+'/app.js'})
const hash=crypto.createHash('sha256')
for(const f of fs.readdirSync(out).sort())hash.update(fs.readFileSync(out+'/'+f))
fs.writeFileSync(out+'/sw.js',fs.readFileSync('public/sw.js','utf8').replace('BUILD_ID',hash.digest('hex').slice(0,14)))
for(const p of ['react','react-dom','scheduler'])fs.copyFileSync('node_modules/'+p+'/LICENSE','../../licenses/'+p+'.txt')
