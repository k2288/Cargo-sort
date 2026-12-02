#!/bin/sh
# Runs ON THE SERVER (sent by .github/workflows/deploy-server.yml). Loads the new image, replaces the
# running container and checks /health. If the new version does not start, the previous one is put back.
# Settings come from the environment: IMAGE, CONTAINER, HOST_PORT, DATA_VOLUME, DEPLOY_DIR.
set -eu

IMAGE="${IMAGE:-cargo-sort-server}"
CONTAINER="${CONTAINER:-cargo}"
HOST_PORT="${HOST_PORT:-8070}"
DATA_VOLUME="${DATA_VOLUME:-cargo-data}"
DEPLOY_DIR="${DEPLOY_DIR:-$HOME/cargo-deploy}"
ENV_FILE="$DEPLOY_DIR/server.env"

cd "$DEPLOY_DIR"
echo "Loading image..."
gunzip -c image.tar.gz | docker load

# Keep the image that is running now, so we can go back to it. On the first deploy that is the image of the
# container you started by hand (if it has the same name).
if docker image inspect "$IMAGE:current" >/dev/null 2>&1; then
  docker tag "$IMAGE:current" "$IMAGE:previous"
elif running=$(docker inspect --format '{{.Image}}' "$CONTAINER" 2>/dev/null); then
  docker tag "$running" "$IMAGE:previous"
fi

start() {
  docker rm -f "$CONTAINER" >/dev/null 2>&1 || true
  if [ -f "$ENV_FILE" ]; then
    docker run -d --name "$CONTAINER" --restart unless-stopped -p "$HOST_PORT:8080" -v "$DATA_VOLUME:/data" \
      --env-file "$ENV_FILE" "$1" >/dev/null
  else
    docker run -d --name "$CONTAINER" --restart unless-stopped -p "$HOST_PORT:8080" -v "$DATA_VOLUME:/data" \
      "$1" >/dev/null
  fi
}

healthy() {
  i=0
  while [ $i -lt 20 ]; do
    if docker exec "$CONTAINER" wget -qO- http://127.0.0.1:8080/health 2>/dev/null | grep -q '"ok":true'; then return 0; fi
    i=$((i + 1)); sleep 2
  done
  return 1
}

echo "Starting $IMAGE:new as $CONTAINER on port $HOST_PORT (data: $DATA_VOLUME)..."
start "$IMAGE:new"
if healthy; then
  docker tag "$IMAGE:new" "$IMAGE:current"
  docker image prune -f >/dev/null 2>&1 || true
  rm -f image.tar.gz
  echo "Deployed. Health: $(docker exec "$CONTAINER" wget -qO- http://127.0.0.1:8080/health)"
  exit 0
fi

echo "The new version did not start. Its log:"
docker logs --tail 40 "$CONTAINER" 2>&1 || true
if docker image inspect "$IMAGE:previous" >/dev/null 2>&1; then
  echo "Putting the previous version back..."
  start "$IMAGE:previous"
  docker tag "$IMAGE:previous" "$IMAGE:current"
  healthy && echo "Previous version is running again." || echo "The previous version did not start either."
fi
exit 1
