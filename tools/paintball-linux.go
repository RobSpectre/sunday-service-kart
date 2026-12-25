// Built in a temporary directory with the validated Paintball player and repo icon.
package main

import (
	"archive/tar"
	"bytes"
	"compress/gzip"
	"crypto/sha256"
	_ "embed"
	"errors"
	"flag"
	"fmt"
	"io"
	"io/fs"
	"os"
	"path/filepath"
	"strings"
)

const (
	game     = "Sunday Service Kart Paintball"
	slug     = "sunday-service-kart-paintball"
	player   = "SundayServiceKart.x86_64"
	manifest = ".paintball-files"
	header   = "[Desktop Entry]\nX-PaintballParty=true\n"
)

//go:embed player.tar.gz
var payload []byte

//go:embed Kart.png
var icon []byte

var version, checksum string

func extract(dir string) error {
	if fmt.Sprintf("%x", sha256.Sum256(payload)) != checksum {
		return errors.New("damaged installer, please download it again")
	}
	gz, err := gzip.NewReader(bytes.NewReader(payload))
	if err != nil {
		return err
	}
	defer gz.Close()
	archive := tar.NewReader(gz)
	paths := []string{manifest, "Kart.png"}
	for {
		h, err := archive.Next()
		if err == io.EOF {
			break
		}
		if err != nil {
			return err
		}
		name := strings.TrimSuffix(h.Name, "/")
		if name == game && h.Typeflag == tar.TypeDir {
			continue
		}
		name, ok := strings.CutPrefix(name, game+"/")
		if !ok || !fs.ValidPath(name) || name == "." || strings.ContainsAny(name, "\n\r") {
			return fmt.Errorf("unexpected file name %q", h.Name)
		}
		switch filepath.Base(name) {
		case manifest, "linux-launcher.py", "SundayServiceKartLauncher.exe":
			return fmt.Errorf("unexpected Paintball Party payload %q", name)
		}
		path := filepath.Join(dir, name)
		paths = append(paths, name)
		switch h.Typeflag {
		case tar.TypeDir:
			if err := os.Mkdir(path, 0755); err != nil {
				return err
			}
		case tar.TypeReg:
			f, err := os.OpenFile(path, os.O_CREATE|os.O_EXCL|os.O_WRONLY, h.FileInfo().Mode().Perm()&0755)
			if err != nil {
				return err
			}
			_, err = io.Copy(f, archive)
			closeErr := f.Close()
			if err != nil {
				return err
			}
			if closeErr != nil {
				return closeErr
			}
		default:
			return fmt.Errorf("unsupported file type for %q", name)
		}
	}
	for name, want := range map[string]string{
		"version.txt":                     version,
		"SundayServiceKart_Data/app.info": "Sunday Service\n" + game,
	} {
		data, err := os.ReadFile(filepath.Join(dir, name))
		if err != nil || strings.TrimSpace(string(data)) != want {
			return fmt.Errorf("expected %s %s in %s", game, version, name)
		}
	}
	for _, name := range []string{player, "UnityPlayer.so", "race-tickets.pdf", "SundayServiceKart_Data/Managed/Assembly-CSharp.dll"} {
		file, err := os.Stat(filepath.Join(dir, name))
		if err != nil || !file.Mode().IsRegular() || file.Size() == 0 || (name == player && file.Mode()&0100 == 0) {
			return fmt.Errorf("missing or invalid Linux player file %s", name)
		}
	}
	if err := os.WriteFile(filepath.Join(dir, "Kart.png"), icon, 0644); err != nil {
		return err
	}
	return os.WriteFile(filepath.Join(dir, manifest), []byte(strings.Join(paths, "\n")), 0600)
}

// Refuse to replace or remove directories containing unowned files. Never use
// paths from an old manifest as deletion targets.
func checkOwned(dir string) error {
	data, err := os.ReadFile(filepath.Join(dir, manifest))
	if err != nil {
		return fmt.Errorf("unrecognized installation in %s", dir)
	}
	known := map[string]bool{}
	for _, path := range strings.Split(string(data), "\n") {
		known[path] = true
	}
	return filepath.WalkDir(dir, func(path string, entry fs.DirEntry, err error) error {
		if err != nil {
			return err
		}
		if entry.Type()&os.ModeSymlink != 0 || (path != dir && !known[strings.TrimPrefix(path, dir+"/")]) {
			return fmt.Errorf("move %s aside before continuing", path)
		}
		return nil
	})
}

func run() error {
	check := flag.Bool("check", false, "verify the bundled player without installing")
	remove := flag.Bool("uninstall", false, "remove this account's Paintball Party installation")
	flag.Parse()
	if flag.NArg() != 0 || (*check && *remove) {
		return errors.New("use --help for options")
	}
	if *check {
		temp, err := os.MkdirTemp("", slug)
		if err != nil {
			return err
		}
		defer os.RemoveAll(temp)
		return extract(temp)
	}
	data := os.Getenv("XDG_DATA_HOME")
	if !filepath.IsAbs(data) {
		home, err := os.UserHomeDir()
		if err != nil {
			return err
		}
		data = filepath.Join(home, ".local", "share")
	}
	if !filepath.IsAbs(data) || strings.ContainsAny(data, "\n\r\t$\"\\%\x60") {
		return errors.New("unsupported characters in the application directory")
	}
	dir := filepath.Join(data, slug)
	apps := filepath.Join(data, "applications")
	shortcut := filepath.Join(apps, slug+".desktop")
	previous, err := os.Lstat(dir)
	if err != nil && !os.IsNotExist(err) {
		return err
	}
	if previous != nil {
		if err := checkOwned(dir); err != nil {
			return err
		}
	}
	old, err := os.ReadFile(shortcut)
	if !os.IsNotExist(err) && (err != nil || !bytes.HasPrefix(old, []byte(header))) {
		return fmt.Errorf("unexpected desktop shortcut at %s", shortcut)
	}
	if *remove {
		if old != nil {
			if err := os.Remove(shortcut); err != nil {
				return err
			}
		}
		if previous != nil {
			return os.RemoveAll(dir)
		}
		return nil
	}

	if err := os.MkdirAll(apps, 0755); err != nil {
		return err
	}
	stage, err := os.MkdirTemp(data, slug+"-")
	if err != nil {
		return err
	}
	defer os.RemoveAll(stage)
	fmt.Println("Installing Paintball Party in", dir)
	if err := extract(stage); err != nil {
		return err
	}
	entry := header + "Type=Application\nName=Sunday Service Kart - Paintball Party\nCategories=Game;SportsGame;\n" +
		"Exec=\"" + filepath.Join(dir, player) + "\"\nIcon=" + filepath.Join(dir, "Kart.png") + "\n"
	tmp := stage + ".desktop"
	if err := os.WriteFile(tmp, []byte(entry), 0644); err != nil {
		return err
	}
	defer os.Remove(tmp)
	backup := stage + ".previous"
	if previous != nil {
		if err := os.Rename(dir, backup); err != nil {
			return err
		}
	}
	if err := os.Rename(stage, dir); err != nil {
		if previous != nil {
			if restore := os.Rename(backup, dir); restore != nil {
				return restore
			}
		}
		return err
	}
	if previous != nil {
		if err := os.RemoveAll(backup); err != nil {
			return err
		}
	}
	if err := os.Rename(tmp, shortcut); err != nil {
		return err
	}
	fmt.Println("Open Paintball Party from your applications menu or run", filepath.Join(dir, player))
	return nil
}

func main() {
	fmt.Println("Sunday Service Kart - Paintball Party", version)
	if err := run(); err != nil {
		fmt.Fprintln(os.Stderr, err)
		os.Exit(1)
	}
	fmt.Println("Done.")
}
