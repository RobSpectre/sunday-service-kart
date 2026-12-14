// Installed shortcuts point here. Portable copies continue to use Unity directly.
package main

import (
	"errors"
	"fmt"
	"io"
	"log"
	"os"
	"os/exec"
	"path/filepath"
	"strings"
	"syscall"
)

const player = "SundayServiceKart.exe"
const launcher = "SundayServiceKartLauncher.exe"
const previous = "SundayServiceKartLauncher.previous.exe"

func installed(dir string) (string, error) {
	data, err := os.ReadFile(filepath.Join(dir, "version.txt"))
	if err != nil {
		return "", err
	}
	tag := "v" + strings.TrimSpace(string(data)) + "-desktop"
	if number(tag) < 0 {
		return "", errors.New("bad version.txt")
	}
	return tag, nil
}

// No terminal window on normal starts. Show progress during a large download.
type progress struct {
	console              *os.File
	total, received, pct int64
}

func (p *progress) Write(b []byte) (int, error) {
	p.received += int64(len(b))
	pct := p.received * 100 / p.total
	if pct != p.pct && p.console != nil {
		fmt.Fprintf(p.console, "\rDownloading Sunday Service Kart... %3d%%", pct)
		p.pct = pct
	}
	return len(b), nil
}

func upgrade(dir string, u update) error {
	tmp, err := os.MkdirTemp("", "SundayServiceKart-")
	if err != nil {
		return err
	}
	defer os.RemoveAll(tmp)
	kernel := syscall.NewLazyDLL("kernel32.dll")
	if ok, _, _ := kernel.NewProc("AllocConsole").Call(); ok != 0 {
		defer kernel.NewProc("FreeConsole").Call()
	}
	console, _ := os.OpenFile("CONOUT$", os.O_WRONLY, 0)
	if console != nil {
		defer console.Close()
	}
	if err = u.download(tmp, &progress{console: console, total: u.Size}); err != nil {
		return err
	}
	if console != nil {
		fmt.Fprintf(console, "\nInstalling %s...\n", u.Tag)
	}
	// Windows keeps the running image locked. Move it out of Setup's way
	// on the same volume and remove it on the next launch.
	exe, old := filepath.Join(dir, launcher), filepath.Join(dir, previous)
	if err = os.Rename(exe, old); err != nil {
		return err
	}
	defer func() {
		if _, err := os.Stat(exe); os.IsNotExist(err) {
			if err = os.Rename(old, exe); err != nil {
				log.Print("Restoring launcher: ", err)
			}
		}
	}()
	cmd := exec.Command(filepath.Join(tmp, setup), "/S")
	cmd.Dir = tmp
	if err = cmd.Run(); err != nil {
		return fmt.Errorf("installer failed: %w", err)
	}
	got, err := installed(dir)
	if err != nil || got != u.Tag {
		return fmt.Errorf("expected %s after setup, found %q", u.Tag, got)
	}
	return nil
}

func run() error {
	exe, err := os.Executable()
	if err != nil {
		return err
	}
	dir := filepath.Dir(exe)
	local, err := os.UserCacheDir()
	if err != nil {
		return err
	}
	if !strings.EqualFold(exe, filepath.Join(local, "Programs", "Sunday Service Kart", launcher)) {
		return errors.New("run the launcher from the installed game folder")
	}
	state := filepath.Join(local, "Sunday Service Kart")
	if err = os.MkdirAll(state, 0700); err != nil {
		return err
	}
	// Exclusive handle, released by Windows even after a crash.
	name, err := syscall.UTF16PtrFromString(filepath.Join(state, "launcher.lock"))
	if err != nil {
		return err
	}
	lock, err := syscall.CreateFile(name, syscall.GENERIC_WRITE, 0, nil, syscall.OPEN_ALWAYS, syscall.FILE_ATTRIBUTE_NORMAL, 0)
	if err != nil {
		return err
	}
	defer syscall.CloseHandle(lock)
	if f, err := os.Create(filepath.Join(state, "launcher.log")); err == nil {
		defer f.Close()
		log.SetOutput(f)
	} else {
		log.SetOutput(io.Discard)
	}
	os.Remove(filepath.Join(dir, previous))
	args := os.Args[1:]
	only := len(args) == 1 && args[0] == "--update-only"
	skip := os.Getenv("SSK_AUTO_UPDATE") == "0"
	if len(args) > 0 && args[0] == "--no-update" {
		skip = true
		args = args[1:]
	}
	if !skip || only {
		current, problem := installed(dir)
		if problem == nil {
			var candidate update
			candidate, problem = check(current)
			if problem == nil && candidate.Tag != "" {
				log.Printf("Updating %s to %s", current, candidate.Tag)
				problem = upgrade(dir, candidate)
			} else if problem == nil {
				log.Printf("%s is current", current)
			}
		}
		if problem != nil {
			log.Print("Update skipped: ", problem)
		}
		if only {
			return problem
		}
	}
	game := exec.Command(filepath.Join(dir, player), args...)
	game.Dir = dir
	if err = game.Run(); err != nil {
		log.Print("Game exited: ", err)
		return err
	}
	return nil
}

func main() {
	if run() != nil {
		os.Exit(1)
	}
}
