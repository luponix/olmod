CFLAGS=-Wall -O2 -g -fPIC

all: olmod.so

mac: olmod.dylib

olmod.so: olmod.o
	$(CC) $(CFLAGS) -shared -o $@ $^ -ldl

olmod.dylib: olmod.o
	$(CC) -dynamiclib -o $@ $^

GAMEMOD_DEPS := $(shell find ../GameMod -name '*.cs') \
	$(wildcard ../GameMod/Core/Resources/lang/*.txt) \
	../GameMod/Core/Resources/meshes ../GameMod/0Harmony.dll mono_build.sh

GameMod.dll: $(GAMEMOD_DEPS)
	./mono_build.sh

clean:
	rm -f olmod.so

dist: olmod.so
	cp -p olmod.so olmod.sh olmodserver.sh ../x64/Release
