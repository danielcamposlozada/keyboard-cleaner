.PHONY: deb install run clean

deb:
	./scripts/build-deb.sh

install: deb
	pkexec apt-get install -y --reinstall "$(CURDIR)/$$(ls dist/*.deb | tail -1)"

run:
	python3 keyboard_cleaner.py

clean:
	rm -rf ./build ./dist
