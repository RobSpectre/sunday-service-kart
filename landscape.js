const repeat = (n, f) => Array.from({ length: n }, (_, i) => f(i)).join("");
const tree = (x, y, k) =>
  `<g transform="translate(${x} ${y}) scale(${k})"><path fill="#774429" d="M-5 0L-3-55H3L6 0"/><circle cy="-57" r="32" fill="#308047"/><circle cy="-65" cx="-8" r="26" fill="#72b537"/><circle cy="-73" cx="-11" r="16" fill="#add531"/></g>`;
function barn(x, y, k) {
  return `<g transform="translate(${x} ${y}) scale(${k})">
<rect x="-40" y="-138" width="50" height="138" rx="24" fill="#bfdaeb"/><path d="M-43 -109Q-42 -158 12 -133L18 -109Z" fill="#5c7485"/>
${repeat(7, (i) => `<path stroke="white" stroke-width="3" d="M-40 ${-105 + 14 * i}h50"/>`)}
<path fill="#c83a26" d="M0 0V-70L18 -98L55 -118L91 -97L110 -70V0Z"/><path fill="#9a2923" d="M110 0V-70H190V0Z"/>
<path fill="#39485f" d="M55 -118H135L172 -98L194 -69H108L91 -97Z"/><path fill="none" stroke="#fef7d7" stroke-width="6" d="M-4 -67L17 -98L55 -118L91 -97L113 -67M0 -63H109M3 0V-64M107 0V-64M27 0V-49H82V0M27 -49L82 0M27 0L82 -49"/><path fill="#422329" stroke="white" stroke-width="3" d="M45 -95h20v20H45Z"/></g>`;
}
export function landscape(i) {
  const town = i > 1,
    night = i === 3;
  const svg = `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1440 520" preserveAspectRatio="none">
<defs><linearGradient id="sky" x2="0" y2="1"><stop stop-color="${["#269ef5", "#ed7356", "#49abda", "#343276"][i]}"/><stop offset=".67" stop-color="${["#9fe8ff", "#ffe391", "#ffe4a4", "#ff8c9a"][i]}"/></linearGradient>
<linearGradient id="road" x2=".16" y2="1"><stop stop-color="#474b63"/><stop offset="1" stop-color="#838699"/></linearGradient></defs>
<path fill="url(#sky)" d="M0 0H1440V520H0Z"/>
<circle cx="906" cy="169" r="74" fill="#fff6b0" opacity="${i === 0 ? 0 : 0.9}"/>
${repeat(10, (j) => `<path transform="translate(${j * 166 - 130} ${76 + ((j * 63) % 151)}) scale(${0.45 + (j % 4) * 0.22})" fill="#fff" opacity="${night ? 0.21 : 0.88}" d="M0 0Q9 -34 50 -29Q77 -109 126 -52Q175 -69 194 -23Q245 -28 263 0Z"/>`)}
${town ? repeat(22, (j) => `<rect x="${j * 70}" y="${38 + ((j * 51) % 159)}" width="74" height="300" fill="${night ? "#493979" : "#b58e74"}" opacity=".6"/>`) : ""}
<path fill="#7fb749" d="M0 250Q260 166 512 274T931 268T1440 211V376H0Z"/>
<path fill="${i ? "#d68436" : "#f9ba23"}" d="M0 254Q360 332 749 254T1440 290V390H0Z"/>
${
  town
    ? repeat(12, (j) => {
        let h = 120 + ((j * 281) % 107) + (night ? 53 : 0);
        return `<g transform="translate(${j * 126 - 12} ${330 - h})"><rect width="126" height="${h}" fill="${(night ? ["#59396a", "#823e62", "#343161"] : ["#a64d35", "#cb6749", "#894337"])[j % 3]}"/><rect x="-3" width="132" height="9" fill="#342943"/>
${repeat(Math.floor(h / 44) * 4, (k) => `<rect x="${12 + (k % 4) * 28}" y="${18 + Math.floor(k / 4) * 41}" width="17" height="27" fill="${(k * j) % 5 < 2 ? "#ffc86c" : "#253056"}"/>`)}
<rect y="${h - 53}" width="126" height="14" fill="${j % 2 ? "#23b9b7" : "#f8544e"}"/></g>`;
      })
    : ""
}
${!town ? barn(613, 297, 0.86) + barn(1240, 291, 1.03) : ""}
${i === 1 ? '<path fill="#ede4be" d="M405 310V170L568 77L730 170V310Z"/><path stroke="#563b29" stroke-width="16" d="M390 170L568 70L740 170M420 183H720"/>' + repeat(5, (j) => `<rect x="${421 + 68 * j}" y="193" width="21" height="117" fill="white"/>`) : ""}
${repeat(31, (j) => tree(j * 48, 305 + ((j * 731) % 17), 0.28 + ((j * 13) % 21) / 49))}
${!town ? repeat(250, (j) => `<path stroke="${j % 2 ? "#ffda42" : "#ffe679"}" stroke-width="4" d="M${j * 6} 347l7 ${-12 - ((j * 17) % 25)}"/>`) : ""}
${tree(80, 340, 1.97) + tree(1420, 340, 1.68) + tree(844, 321, 1)}
<path stroke="#9c5f30" stroke-width="6" d="M0 326H1440M0 340H1440"/>${repeat(30, (j) => `<path stroke="#94512b" stroke-width="9" d="M${j * 51} 351v-40"/>`)}
<path fill="#95ca34" d="M0 349H1440V520H0Z"/>
<path fill="url(#road)" d="M0 430L1440 328V520H0Z"/>
<path stroke="white" stroke-width="10" d="M0 430L1440 328"/><path stroke="#f33835" stroke-width="10" stroke-dasharray="57 57" d="M0 430L1440 328"/>
<path stroke="white" stroke-width="9" stroke-dasharray="175 100" opacity=".6" d="M0 514L1440 377"/></svg>`;
  return 'url("data:image/svg+xml,' + encodeURIComponent(svg) + '")';
}

// Title-screen scenery in three depth layers.
export function horizon() {
  const sky = `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1600 900" preserveAspectRatio="none">
<defs>
<linearGradient id="sky" x2="0" y2="1"><stop stop-color="#0662d9"/><stop offset=".33" stop-color="#14b6ff"/><stop offset=".56" stop-color="#c6f8ff"/></linearGradient>
<linearGradient id="road" x2="0" y2="1"><stop stop-color="#858ea7"/><stop offset=".5" stop-color="#4c5b79"/><stop offset="1" stop-color="#1c243f"/></linearGradient>
<linearGradient id="puff" x2=".1" y2="1"><stop stop-color="white"/><stop offset=".55" stop-color="#fcfeff"/><stop offset="1" stop-color="#9de3ff"/></linearGradient>
</defs>
<path fill="url(#sky)" d="M0 0H1600V900H0Z"/>
${repeat(28, (j) => `<path transform="rotate(${j * 13} 800 429)" fill="white" opacity=".09" d="M800 429L-220 250V376Z"/>`)}
${repeat(17, (j) => `<g transform="translate(${j * 103 - 140} ${200 + ((j * 111) % 250)}) scale(${0.56 + (j % 4) * 0.31})"><path fill="url(#puff)" d="M-60 28Q-60 -10 5 0C0 -45 45 -82 106 -54C143 -163 276 -104 264 -27Q320 -50 354 22Z"/></g>`)}
<path fill="#7dbdd4" d="M0 431Q143 285 340 375T650 368T1010 420T1320 349T1600 327V600H0Z"/>
<path fill="#6eb935" d="M0 380Q270 335 580 438Q1150 327 1600 384V700H0Z"/>
<path fill="#ffcc14" d="M0 417L800 488L1600 405V700H0Z"/>
${barn(92, 452, 1.18)}
${repeat(35, (j) => tree(j * 49, 458 + Math.sin(j) * 13, 0.42 + (j % 4) * 0.21))}
${tree(15, 466, 2.18) + tree(1550, 450, 2.4)}
${repeat(
  2,
  (
    j,
  ) => `<g transform="translate(${1300 + j * 135} ${241 + j * 63}) scale(${1 - j * 0.34})">
<path fill="#f2fcff" stroke="#75abc5" stroke-width="3" d="M-13 224L-5 0H5L13 224Z"/>
<g>${repeat(3, (k) => `<path transform="rotate(${k * 120})" fill="#fff" stroke="#81b3cd" stroke-width="3" d="M-4 0L-10 -54L0 -138L10 -45L4 0Z"/>`)}<circle r="14" fill="#e54036"/><animateTransform attributeName="transform" type="rotate" from="0" to="360" dur="9s" repeatCount="indefinite"/></g></g>`,
)}
${repeat(320, (j) => `<path stroke="${j % 2 ? "#ffee4f" : "#e6a214"}" stroke-width="6" d="M${j * 5} 513l12 ${-20 - ((j * 23) % 50)}"/>`)}
<path fill="#89da25" d="M0 500H1600V700H0Z"/>
<path stroke="#faf6d5" stroke-width="12" d="M0 483Q800 433 1600 483M0 512Q800 437 1600 512"/>
${repeat(31, (j) => `<rect x="${j * 54}" y="${444 - 35 * Math.sin(j * 0.105)}" width="12" height="78" fill="#fffae5"/>`)}
<path fill="url(#road)" d="M-400 900V666L646 450H954L2000 666V900Z"/>
${repeat(
  2,
  (
    k,
  ) => `<g transform="${k ? "translate(1600 0) scale(-1 1)" : ""}"><path stroke="#fff" stroke-width="30" d="M650 448L-80 618"/><path stroke="#ff3930" stroke-width="31" stroke-dasharray="81 81" d="M650 448L-80 618"/>
${repeat(35, (j) => `<path d="M800 450L${-350 + j * 30} 916h${(j % 3) + 3}Z" fill="white" opacity=".${(j % 3) + 2}5" fill-opacity=".22"/>`)}
<path d="M300 900L730 450L360 900Z" fill="white" opacity=".38"/></g>`,
)}
</svg>`;
  return 'url("data:image/svg+xml,' + encodeURIComponent(sky) + '")';
}
