#!/bin/sh
exec `dirname $0`/olmod.sh -nographics -batchmode "$@" -worker-cpus 2
