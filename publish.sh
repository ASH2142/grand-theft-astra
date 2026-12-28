#!/bin/sh
# Публикует готовую сборку asstra/WebRelease на GitHub Pages. Исходники Unity не отправляются.
set -e
cd "$(dirname "$0")"
NAME=astra-theft-auto
USER=$(gh api user --jq .login)
MAIL="$(gh api user --jq .id)+$USER@users.noreply.github.com"
[ -s asstra/WebRelease/street.js ] && ls asstra/WebRelease/Build/*.wasm.unityweb >/dev/null
gh repo view "$USER/$NAME" >/dev/null 2>&1 || gh repo create "$NAME" --public --description "Grand Theft Astra — веб-сборка"
mkdir -p Pages
[ -d Pages/.git ] || git -C Pages init -q -b main
rsync -a --delete --exclude .git --exclude .DS_Store --exclude '*DoNotShip' asstra/WebRelease/ Pages/
cd Pages
git add -A
# Один коммит без истории: каждая сборка весит около 19 МБ.
git -c user.name="$USER" -c user.email="$MAIL" commit -q --amend -m "Веб-сборка" 2>/dev/null ||
  git -c user.name="$USER" -c user.email="$MAIL" commit -q -m "Веб-сборка"
TOKEN_HELPER='!gh auth git-credential'
git -c credential.helper= -c credential.helper="$TOKEN_HELPER" push -q -f "https://github.com/$USER/$NAME.git" main
gh api "repos/$USER/$NAME/pages" >/dev/null 2>&1 ||
  gh api -X POST "repos/$USER/$NAME/pages" -f 'source[branch]=main' -f 'source[path]=/' >/dev/null
echo "https://$(echo "$USER" | tr A-Z a-z).github.io/$NAME/"
