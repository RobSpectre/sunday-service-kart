package main

import (
	"bytes"
	"crypto/ed25519"
	"crypto/sha256"
	"crypto/x509"
	"encoding/pem"
	"fmt"
	"io"
	"net/http"
	"net/url"
	"os"
	"path/filepath"
	"strings"
	"testing"
)

func fixture(tag string, data []byte) string {
	return fmt.Sprintf(`{"tag_name":%q,"prerelease":true,"assets":[
 {"name":%q,"size":%d,"state":"uploaded","digest":"sha256:%x"},
 {"name":%q,"size":64,"state":"uploaded"}]}`, tag, setup, len(data), sha256.Sum256(data), signature)
}

func TestSelection(t *testing.T) {
	good := fixture("v0.10.0-desktop", []byte("ok"))
	for _, bad := range []string{
		strings.Replace(good, "prerelease", "draft", 1),
		strings.Replace(good, "Windows.ed25519", "Linux.ed25519", 1),
		strings.Replace(good, "uploaded", "pending", 1),
		strings.Replace(good, "sha256:", "", 1),
		strings.Replace(good, `"size":2`, `"size":536870913`, 1),
		strings.Replace(good, "v0.10.0-desktop", "v0.10.0", 1),
		strings.Replace(good, "v0.10.0-desktop", "v0.10.0-desktop/../../evil", 1),
		strings.Replace(good, setup, "Sunday-Service-Kart-Windows.zip", 1),
		fixture("v0.8.0-desktop", []byte("old")),
	} {
		u, err := latest([]byte("["+bad+"]"), "v0.9.0-desktop")
		if err != nil || u.Tag != "" {
			t.Fatal("accepted invalid update", bad)
		}
	}
	data := []byte("[" + good + "," + fixture("v0.9.3-desktop", []byte("older")) + "]")
	u, err := latest(data, "v0.9.2-desktop")
	if err != nil || u.Tag != "v0.10.0-desktop" {
		t.Fatal(u, err)
	}
	if u, err = latest(data, u.Tag); err != nil || u.Tag != "" {
		t.Fatal("reinstalled current release")
	}
	if _, err = latest(data, "unknown"); err == nil {
		t.Fatal("invalid local version allowed")
	}
}

type reply map[string][]byte

func (r reply) RoundTrip(req *http.Request) (*http.Response, error) {
	b, ok := r[req.URL.String()]
	if !ok {
		return nil, fmt.Errorf("unexpected URL %v", req.URL)
	}
	return &http.Response{StatusCode: 200, Body: io.NopCloser(bytes.NewReader(b)), ContentLength: -1}, nil
}

func TestDownload(t *testing.T) {
	defer func() { client.Transport = nil }()
	data := []byte("Windows Setup")
	list := []byte("[" + fixture("v1.2.3-desktop", data) + "]")
	u, err := latest(list, "v0.8.0-desktop")
	if err != nil {
		t.Fatal(err)
	}
	r := reply{feed: list, u.url(signature): make([]byte, 64)}
	client.Transport = r
	if _, err = check("v0.8.0-desktop"); err == nil {
		t.Fatal("forged signature accepted")
	}
	for _, b := range [][]byte{data[:2], append([]byte("x"), data...), bytes.Repeat([]byte{42}, len(data))} {
		r[u.url(setup)] = b
		if u.download(t.TempDir(), io.Discard) == nil {
			t.Fatal("corrupt download accepted")
		}
	}
	r[u.url(setup)] = data
	if err = u.download(t.TempDir(), io.Discard); err != nil {
		t.Fatal(err)
	}
	for _, address := range []string{"http://github.com/", "https://github.com.example.com/", "https://example.com/"} {
		dest, _ := url.Parse(address)
		if client.CheckRedirect(&http.Request{URL: dest}, nil) == nil {
			t.Fatal("unexpected redirect", address)
		}
	}
}

// Exercise the real release signer against the launcher's embedded public key.
func TestSignedSetup(t *testing.T) {
	dir := os.Getenv("SSK_TEST_RELEASE")
	if dir == "" {
		t.Skip("Set SSK_TEST_RELEASE to the signed release directory")
	}
	read := func(file string) []byte {
		b, err := os.ReadFile(filepath.Join(dir, file))
		if err != nil {
			t.Fatal(err)
		}
		return b
	}
	data, sig := read(setup), read(signature)
	tag := "v" + strings.TrimSpace(string(read("../Windows/version.txt"))) + "-desktop"
	list := []byte("[" + fixture(tag, data) + "]")
	u, err := latest(list, "v0.0.0-desktop")
	if err != nil {
		t.Fatal(err)
	}
	defer func() { client.Transport = nil }()
	r := reply{feed: list, u.url(signature): sig, u.url(setup): data}
	client.Transport = r
	got, err := check("v0.0.0-desktop")
	if err != nil || got != u {
		t.Fatal(got, err)
	}
	if err = got.download(t.TempDir(), io.Discard); err != nil {
		t.Fatal(err)
	}
	block, _ := pem.Decode([]byte(publicPEM))
	key, _ := x509.ParsePKIXPublicKey(block.Bytes)
	for _, tamper := range []update{{"v999.0.0-desktop", u.Hash, u.Size}, {tag, u.Hash, u.Size + 1}, {tag, strings.Repeat("0", 64), u.Size}} {
		if ed25519.Verify(key.(ed25519.PublicKey), tamper.message(), sig) {
			t.Fatal("accepted edited manifest")
		}
	}
}
