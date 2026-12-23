#!/bin/sh
exec `dirname $0`/olmod.sh -nographics -batchmode -internet "$@" -worker-cpus 2
