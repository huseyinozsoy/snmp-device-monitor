#!/usr/bin/env bash
# Kullanım: ./scripts/devices.sh up | down
set -euo pipefail
IMAGE=snmp-sim-device

case "${1:-}" in
  up)
    podman build -t "$IMAGE" devices/
    for i in 1 2 3; do
      podman run -d --name "switch-0$i" --hostname "switch-0$i" -p "116$i:161/udp" "$IMAGE"
    done
    ;;
  down)
    podman rm -f switch-01 switch-02 switch-03
    ;;
  *)
    echo "Kullanım: $0 up|down"
    exit 1
    ;;
esac