// The static links still go to the latest release if the public API is unavailable.
async function latest() {
  const response = await fetch('https://api.github.com/repos/mignoni/brisa/releases/latest', {cache: 'no-store'});
  if (!response.ok) return;
  const release = await response.json();
  const tag = release.tag_name;
  if (release.draft || release.prerelease || !/^v\d+\.\d+\.\d+$/.test(tag)) return;
  const name = 'Brisa-' + tag.slice(1) + '-win-x64.exe';
  const url = 'https://github.com/mignoni/brisa/releases/download/' + tag + '/' + name;
  if (!release.assets.some(a => a.state === 'uploaded' && a.browser_download_url === url)) return;
  for (const link of document.querySelectorAll('.download')) link.href = url;
  document.querySelector('#version').textContent = tag;
}
latest().catch(() => {});
window.addEventListener('pageshow', event => {
  if (event.persisted) location.reload();
});
