// The Windows installer and the Linux archive use the same signed manifest
// format. The asset name binds a signature to exactly one platform.
package main

import (
	"context"
	"crypto/ed25519"
	"crypto/sha256"
	"crypto/x509"
	"encoding/hex"
	"encoding/json"
	"encoding/pem"
	"errors"
	"fmt"
	"io"
	"net/http"
	"net/url"
	"os"
	"path/filepath"
	"regexp"
	"strconv"
	"strings"
	"time"
)

const (
	repo      = "RobSpectre/sunday-service-kart"
	feed      = "https://api.github.com/repos/" + repo + "/releases?per_page=15"
	setup     = "Sunday-Service-Kart-Setup.exe"
	signature = "Windows.ed25519"
	maxSize   = 512 << 20
	publicPEM = `-----BEGIN PUBLIC KEY-----
MCowBQYDK2VwAyEALWSHLm6lwxufkI9odh1KyJYF6s4YBtAtFMzCJ8Zp+fE=
-----END PUBLIC KEY-----`
)

type release struct {
	Tag    string `json:"tag_name"`
	Draft  bool
	Assets []struct {
		Name, State, Digest string
		Size                int64
	}
}

type update struct {
	Tag, Hash string
	Size      int64
}

var desktopTag = regexp.MustCompile(`^v(0|[1-9][0-9]{0,4})\.(0|[1-9][0-9]{0,4})\.(0|[1-9][0-9]{0,4})-desktop$`)

func number(tag string) int64 {
	parts := desktopTag.FindStringSubmatch(tag)
	if parts == nil {
		return -1
	}
	var result int64
	for _, part := range parts[1:] {
		n, _ := strconv.ParseInt(part, 10, 64)
		result = result*100000 + n
	}
	return result
}

func latest(data []byte, current string) (update, error) {
	var list []release
	if err := json.Unmarshal(data, &list); err != nil {
		return update{}, err
	}
	best := number(current)
	if best < 0 {
		return update{}, errors.New("invalid installed version")
	}
	var result update
	for _, r := range list {
		v := number(r.Tag)
		if r.Draft || v <= best {
			continue
		}
		var signed bool
		candidate := update{Tag: r.Tag}
		for _, a := range r.Assets {
			if a.State != "uploaded" {
				continue
			}
			switch a.Name {
			case signature:
				signed = a.Size == ed25519.SignatureSize
			case setup:
				hash, ok := strings.CutPrefix(a.Digest, "sha256:")
				if !ok || len(hash) != 64 || a.Size < 1 || a.Size > maxSize {
					continue
				}
				if _, err := hex.DecodeString(hash); err != nil {
					continue
				}
				candidate.Hash = hash
				candidate.Size = a.Size
			}
		}
		if signed && candidate.Size > 0 {
			result = candidate
			best = v
		}
	}
	return result, nil
}

func (u update) message() []byte {
	return []byte(fmt.Sprintf("%s\n%s\n%d\n%s\n", u.Tag, setup, u.Size, u.Hash))
}

func (u update) url(name string) string {
	return "https://github.com/" + repo + "/releases/download/" + u.Tag + "/" + name
}

var client = http.Client{CheckRedirect: func(req *http.Request, via []*http.Request) error {
	if len(via) < 5 && req.URL.Scheme == "https" && req.URL.User == nil {
		switch req.URL.Host {
		case "github.com", "release-assets.githubusercontent.com", "objects.githubusercontent.com":
			return nil
		}
	}
	return errors.New("unexpected release redirect")
}}

func fetch(ctx context.Context, address string, limit int64, dest io.Writer) error {
	req, err := http.NewRequestWithContext(ctx, http.MethodGet, address, nil)
	if err != nil {
		return err
	}
	req.Header.Set("User-Agent", "Sunday-Service-Kart-Windows")
	res, err := client.Do(req)
	if err != nil {
		// Redirects to the release CDN can include temporary credentials.
		var requestError *url.Error
		if errors.As(err, &requestError) {
			return requestError.Err
		}
		return err
	}
	defer res.Body.Close()
	if res.StatusCode != http.StatusOK || res.ContentLength > limit {
		return fmt.Errorf("unexpected release response: %s", res.Status)
	}
	n, err := io.Copy(dest, io.LimitReader(res.Body, limit+1))
	if err != nil {
		return err
	}
	if n > limit {
		return errors.New("oversize download")
	}
	return nil
}

func check(current string) (update, error) {
	ctx, cancel := context.WithTimeout(context.Background(), 6*time.Second)
	defer cancel()
	var data strings.Builder
	if err := fetch(ctx, feed, 2_000_000, &data); err != nil {
		return update{}, err
	}
	u, err := latest([]byte(data.String()), current)
	if err != nil || u.Tag == "" {
		return update{}, err
	}
	var sig strings.Builder
	if err = fetch(ctx, u.url(signature), ed25519.SignatureSize, &sig); err != nil {
		return update{}, err
	}
	block, _ := pem.Decode([]byte(publicPEM))
	key, err := x509.ParsePKIXPublicKey(block.Bytes)
	if err != nil {
		return update{}, err
	}
	if !ed25519.Verify(key.(ed25519.PublicKey), u.message(), []byte(sig.String())) {
		return update{}, errors.New("invalid Windows signature")
	}
	return u, nil
}

func (u update) download(dir string, progress io.Writer) error {
	ctx, cancel := context.WithTimeout(context.Background(), 5*time.Minute)
	defer cancel()
	out, err := os.OpenFile(filepath.Join(dir, setup), os.O_CREATE|os.O_EXCL|os.O_WRONLY, 0600)
	if err != nil {
		return err
	}
	hash := sha256.New()
	err = fetch(ctx, u.url(setup), u.Size, io.MultiWriter(out, hash, progress))
	stat, statErr := out.Stat()
	closeErr := out.Close()
	if err != nil {
		return err
	}
	if statErr != nil {
		return statErr
	}
	if closeErr != nil {
		return closeErr
	}
	if stat.Size() != u.Size || hex.EncodeToString(hash.Sum(nil)) != u.Hash {
		return errors.New("Windows download failed integrity check")
	}
	return nil
}
