#!/usr/bin/env bash
# Starts or stops three simulated SNMP devices.
# Usage: ./scripts/devices.sh up | down
set -euo pipefail
IMAGE=snmp-sim-device

case "${1:-}" in
  up)
    podman build -t "$IMAGE" devices/
    for i in 1 2 3; do
      # --replace: running "up" again recreates the containers instead of failing on the name
      podman run -d --replace --name "switch-0$i" --hostname "switch-0$i" -p "116$i:161/udp" "$IMAGE"
    done
    ;;
  down)
    podman rm -f switch-01 switch-02 switch-03
    ;;
  *)
    echo "Usage: $0 up|down"
    exit 1
    ;;
esac