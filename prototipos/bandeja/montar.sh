#!/bin/bash
# Junta tudo em um index.html que abre com dois cliques, sem servidor.
cd "$(dirname "$0")"; T=$(mktemp -d)
npx --yes esbuild src/view/app.js --bundle --minify --charset=utf8 --loader:.jpg=dataurl --outfile="$T/a.js" --log-level=warning || exit 1
npx --yes esbuild src/estilo.css --bundle --minify --charset=utf8 --loader:.woff2=dataurl --outfile="$T/a.css" --log-level=warning || exit 1
python -c "
import sys; r=lambda p:open(p,encoding='utf8').read()
open('index.html','w',encoding='utf8').write(r('src/pagina.html').replace('/*CSS*/',r(sys.argv[2])).replace('/*JS*/',r(sys.argv[1]).replace('</script','<\\\\/script')))" "$(cygpath -w $T/a.js)" "$(cygpath -w $T/a.css)"
ls -la index.html
