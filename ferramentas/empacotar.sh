#!/bin/bash
# Junta a interface em ui/app.js. Antes, rode "npm install" uma vez.
cd "$(dirname "$0")/.."
npx esbuild web/app.js --bundle --minify --charset=utf8 --format=iife --loader:.woff2=dataurl --loader:.css=text --outfile=ui/app.js --log-level=warning
ls -l ui/app.js
