#!/bin/zsh
while read -r l; do [ -n "$l" ] && python3 run.py Release ${=l}; done
