# Putting the game on a website

The WebGL build is a folder of static files. No server code is needed.

## Build

With the editor closed (Unity 6000.6.8f1 with the Web module):

```bash
Unity.exe -batchmode -nographics -quit -projectPath <repo> -buildTarget WebGL \
  -executeMethod WebGLBuilder.Build -logFile webgl.log
```

Output: `build/WebGL/` (override with `TD_BUILD_DIR`), and the size of every file in
[media/phase6/build-size.md](media/phase6/build-size.md). The page pictures are taken from `docs/media/phase6/`.

## Serve it locally

Opening `index.html` from disk does not work; serve the folder over HTTP:

```bash
python -m http.server 8000 --directory build/WebGL
```

Then open <http://localhost:8000/> (add `?perf=1` for the frame-rate probe: it measures 60 s from wave 8, or from F9).

## Upload

Copy the whole contents of `build/WebGL/` to any static host, keeping the layout. There is no deploy workflow:
building in CI needs a Unity licence stored as repository secrets, which this repository does not have, so the build
is made locally and uploaded by hand.

- The files are Gzip-compressed with a JavaScript fallback, so no special headers are needed. A host that sends
  `Content-Encoding: gzip` for `*.unityweb` lets the browser do the decompression, which starts faster.
- Serve over HTTPS.
- After a new upload, clear the host's or CDN's cache: file names do not change between builds.
- GitHub Pages: put the folder's contents on the branch or folder that Pages serves. This keeps build output in git,
  so use a separate branch.

## Embed

```html
<iframe src="https://example.org/tower-defence/index.html?embed=1"
        title="Tower Defence, playable demo"
        width="1280" height="720" style="border:0; max-width:100%; aspect-ratio:16/9; height:auto"
        allow="fullscreen; autoplay" allowfullscreen loading="lazy"></iframe>
```

Recommended sizes (16:9): 1280x720, or 960x540 as the smallest where the HUD is still comfortable.

- `?embed=1` removes the title, the privacy text and the margins, so the game fills the frame. Keep the privacy
  note on the embedding page instead.
- Nothing but the page and one poster picture loads until the visitor clicks "Click to play".
- Phones, tablets and browsers without WebGL 2 see screenshots instead.
- Keyboard input reaches the game only after the visitor has clicked inside the frame.

## Privacy and licences

Before publishing, read [legal/assets-and-web-publishing.md](legal/assets-and-web-publishing.md) (not legal advice).

- Your site's privacy notice should say who you are, give a contact address and name the host that receives
  visitors' IP addresses. The page's own note covers only what the game does.
- The game stores sound and interface settings (PlayerPrefs) in the browser's IndexedDB. Data caching is off.
- After uploading, check the deployed page in the browser's developer tools (Application and Network tabs): no
  cookies and no requests to other domains, including `unity3d.com`. Put anything you find in the notice.
- Credits are in the game's title screen; `THIRD_PARTY_NOTICES.md` lists the licences.
