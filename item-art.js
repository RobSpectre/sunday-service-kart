// The reel artwork uses a 128-unit drawing grid. Keep the weight of the main
// silhouettes above a pixel even in the 30px slot, with finer inset highlights.
const ink = "#1a1133";
const white = "#fffef4";
const lemon = "#ffffad";
const gold = "url(#gold)";
const red = "url(#red)";
const green = "url(#green)";
const chrome = "url(#chrome)";
const ice = "url(#ice)";
const amber = "url(#amber)";

function ramp(id, colors, across = false) {
  const stops = colors.map(
    (c, i) => `<stop offset="${i / (colors.length - 1)}" stop-color="${c}"/>`,
  );
  return `<linearGradient id="${id}" x2="${+across}" y2="${+!across}">${stops.join("")}</linearGradient>`;
}

const gradients = {
  gold: ramp("gold", ["#fff996", "#ffdf24", "#ffb400", "#ff7207", "#ffb328"]),
  red: ramp("red", ["#ff8353", "#ff322f", "#f50739", "#a10952"]),
  green: ramp("green", ["#d3ff47", "#6eec21", "#02bc79", "#006968"]),
  amber: ramp("amber", ["#fff577", "#ffd22e", "#ff9e1c", "#d74a09"]),
  chrome: ramp(
    "chrome",
    ["#4093bf", "#defffe", "#7df4ff", "#13b6d7", "#2761aa", "#8eeeff"],
    true,
  ),
  ice: ramp("ice", ["#fff", "#dbfdff", "#7adfff", "#6179de"]),
  straw: ramp("straw", [
    "#ffbd19",
    "#fff96f",
    "#ffda27",
    "#ff9410",
    "#d75208",
    "#fc972c",
  ]),
  mud: ramp("mud", ["#df8841", "#aa4b25", "#673037", "#ad5224"]),
  wind: ramp("wind", ["#fff", "#66f7ff", "#4498ff", "#9244f1"]),
  bloom: ramp("bloom", ["#ffc5e7", "#ff5ead", "#e10671"]),
  rind: ramp("rind", ["#ffdd4c", "#ff9b10", "#ff6812", "#d13007"]),
};
const cut = (d, fill) => `<path fill="${fill}" d="${d}"/>`;
const paint = (d, fill) => `<path stroke="none" fill="${fill}" d="${d}"/>`;
const line = (d, color, w) =>
  `<path fill="none" stroke="${color}" stroke-width="${w}" d="${d}"/>`;
const oval = (x, y, rx, ry, fill, stroke = "none", w = 4) =>
  `<ellipse cx="${x}" cy="${y}" rx="${rx}" ry="${ry}" fill="${fill}" ${stroke === ink ? "" : `stroke="${stroke}" stroke-width="${w}"`}/>`;
const turn = (degrees, drawing, x = 64, y = 64) =>
  `<g transform="rotate(${degrees} ${x} ${y})">${drawing}</g>`;
function glint(x, y, size, color = white) {
  return (
    `<g transform="translate(${x} ${y}) scale(${size / 10})">` +
    paint("M0-12Q2-2 10 0Q2 2 0 12Q-2 2-10 0Q-2-2 0-12Z", color) +
    "</g>"
  );
}

// Two twine bands around a rectangular field bale.
function hay() {
  return turn(
    -14,
    cut("M9 49L32 33H119V78L96 95H9Z", "url(#straw)") +
      paint("M13 50L34 36H112L93 50Z", lemon) +
      paint("M96 54L116 40V77L96 91Z", "#d4710f") +
      line("M17 62H63M37 73H87M16 85H78", "#fff288", 5) +
      line("M29 93V51L52 35M73 93V51L96 35", "#79331f", 8) +
      glint(16, 50, 9),
  );
}

// The arcing handle, spill and droplets follow the same swing.
function mud() {
  const handle = "M19 55C2 8 95-15 102 50";
  return turn(
    11,
    line(handle, white, 17) +
      line(handle, ink, 14) +
      line(handle, ice, 6) +
      cut("M35 12Q53 2 74 9L73 21Q51 17 39 25Z", red) +
      line("M43 15L59 12", white, 3) +
      cut("M18 46Q63 29 109 45L99 104Q63 126 30 106Z", chrome) +
      line("M32 99Q63 114 96 98", "#2763aa", 5) +
      line("M36 105Q64 117 94 104", white, 3) +
      line("M83 65L79 94", "#2764a8", 7) +
      line("M92 69L89 89", "#9bf7fa", 3) +
      oval(63, 48, 49, 17, ice, ink) +
      cut(
        "M15 47Q10 35 25 34Q32 17 49 32Q64 22 75 38Q96 25 100 45Q119 54 104 62Q100 64 98 73C97 85 82 83 83 71Q86 61 79 61Q68 61 69 73L70 85C69 104 48 102 50 84L49 70Q47 60 40 71Q33 80 26 74Q22 71 23 62Q12 59 15 47Z",
        "url(#mud)",
      ) +
      paint(
        "M19 49Q14 37 30 38Q36 23 49 37Q67 27 74 45C40 52 40 40 19 49Z",
        "#db7934",
      ) +
      line(
        "M25 44L34 40Q37 34 43 37M56 58L57 74M56 82V85M81 42Q88 38 93 44",
        "#ffc177",
        4,
      ) +
      oval(17, 88, 7, 10, "url(#mud)", ink) +
      oval(15, 85, 2, 3, lemon) +
      oval(109, 19, 6, 8, "url(#mud)", ink) +
      glint(33, 94, 9),
  );
}

// A tumbleweed with a scowl peeking out between intertwined branches.
function weed() {
  const twig = (d, color) => line(d, "#6b2419", 11) + line(d, color, 5);
  return (
    cut(
      "M18 53L9 30L25 38L34 21L66 13L83 23L107 16L103 35L119 55L112 76L119 96L103 95L90 113L67 111L48 121L31 109L17 115L19 98L7 76Z",
      amber,
    ) +
    oval(64, 68, 50, 45, "#7e2f22") +
    twig("M18 82Q38 4 109 46Q99 85 53 109Q6 94 24 49", "#ffcd38") +
    twig("M13 70Q74 98 105 39Q119 82 85 104Q52 98 23 40", "#ffaa16") +
    twig("M41 110Q27 53 79 24Q115 49 90 101Q54 112 19 77", "#f88b13") +
    cut("M43 34Q13 30 16 8Q48 10 50 26Q52 9 73 6Q71 31 43 34Z", green) +
    line("M28 15L43 29M62 15L49 29", lemon, 3) +
    twig("M19 61Q47 11 99 38M14 82L50 36Q60 26 89 26", "#ffda43") +
    paint("M31 44L69 53L100 36L103 72Q81 92 34 78Z", ink) +
    cut(
      "M31 47L68 60Q64 88 42 78Q28 69 31 47ZM71 60L101 42Q107 75 88 78Q73 80 71 60Z",
      white,
    ) +
    oval(56, 66, 6.5, 10, ink) +
    oval(85, 63, 6.5, 11, ink) +
    oval(57, 63, 2.6, 3, white) +
    oval(86, 60, 2.6, 3, white) +
    twig("M18 70Q66 104 109 68M36 85L72 103L107 83", "#ffcc30") +
    line("M22 58L32 45M60 31L75 29M55 87L72 88", lemon, 4)
  );
}

function cider() {
  return turn(
    16,
    cut(
      "M47 21H81V33C81 42 103 43 103 64V104Q103 119 64 119Q25 119 25 104V64C25 43 47 42 47 33Z",
      red,
    ) +
      paint("M31 66C31 43 55 49 54 26L72 26Q70 47 96 54L98 66Z", "#ff8510") +
      line("M36 55L48 46M32 103Q37 111 54 111", lemon, 5) +
      cut("M42 11Q64 4 86 11L88 25Q65 30 40 25Z", gold) +
      line("M47 16L47 22M56 14V22M66 14V22M77 15V22", "#bc4414", 3) +
      line("M45 12Q59 8 80 12", white, 3) +
      cut("M25 60Q64 68 103 60V94Q64 106 25 94Z", "#fff0b8") +
      paint("M84 65L99 64V91L84 94Z", "#ffa944") +
      cut(
        "M64 63C43 48 32 69 42 87Q53 106 64 97Q78 106 89 86C99 66 81 51 64 63Z",
        red,
      ) +
      cut("M62 58Q62 41 87 41Q83 61 62 58Z", green) +
      line("M63 62Q61 52 53 48", "#5f261d", 4) +
      paint("M61 67L52 84H62L59 99L80 76H69L76 67Z", lemon) +
      paint(
        "M14 69L1 47L13 50L6 32L17 32L21 56L10 54ZM108 83L114 65L104 68L110 45L121 43L114 60L125 57Z",
        "#ffef39",
      ) +
      glint(38, 52, 9),
  );
}

// The comb and swept neck feathers give the rooster a forward lean.
function rooster() {
  return (
    cut(
      "M36 49Q8 45 9 23Q11 13 28 21Q24 2 43 7Q54 9 58 21Q67 4 79 12Q91 16 84 37L69 49Z",
      red,
    ) +
    line("M36 14Q43 12 49 20M71 19Q78 15 78 22M16 25L22 27", "#ffd299", 4) +
    cut("M62 81Q102 69 100 102Q98 126 80 119Q65 116 62 81Z", red) +
    line("M92 104Q91 114 85 113", "#ff9472", 4) +
    cut(
      "M8 106Q16 88 20 78L9 81Q16 60 29 54L18 52Q44 19 75 32Q97 40 97 75Q99 93 71 101L76 114L53 110L42 122L35 112L13 117L22 102Z",
      ice,
    ) +
    paint(
      "M16 101Q36 68 43 80Q59 110 70 102L65 96Q52 92 48 69Q42 57 28 64L33 57L26 54Q47 25 71 35L82 43L70 64L53 80Q54 93 63 98L38 89Z",
      white,
    ) +
    paint(
      "M13 110L33 88L30 105L44 99L44 114L34 108L19 113L24 101Z",
      "#227995",
    ) +
    cut("M47 45Q54 82 76 72Q87 68 82 54Z", white) +
    paint("M39 35Q64 41 91 53Q80 68 61 55Z", ink) +
    oval(70, 61, 8, 10, ink) +
    oval(68, 59, 3.5, 3.5, white) +
    cut("M80 64Q101 48 120 76L96 77L106 89Q88 98 76 84L69 83Z", gold) +
    line("M77 79L106 76", "#843114", 4) +
    line("M88 65Q98 60 107 68", lemon, 3) +
    paint("M7 64Q10 46 26 48L16 54L25 53Z", "#26eddb")
  );
}

function lucky() {
  const arch =
    "M19 16H46V34H40C30 70 44 90 64 90C84 90 98 70 88 34H82V16H109L111 33H106C124 84 100 117 64 117C28 117 4 84 22 33H17Z";
  return turn(
    -13,
    cut(arch, gold) +
      line(
        "M25 23H39M89 23H103M27 40Q12 88 50 105M91 99Q110 81 105 55",
        lemon,
        5,
      ) +
      line("M19 32H40M89 32H107", "#c45515", 3) +
      [1, -1]
        .map((sign) =>
          [46, 63, 80]
            .map(
              (y, i) =>
                oval(64 + sign * [33, 35, 31][i], y + 1, 4, 5, "#fff885") +
                oval(64 + sign * [33, 35, 31][i], y, 4, 4, "#792e21"),
            )
            .join(""),
        )
        .join("") +
      cut(
        "M64 57L73 73L93 76L79 90L81 109L64 100L47 109L50 90L36 76L55 73Z",
        green,
      ) +
      paint("M64 61L63 85L43 78L56 77Z", "#dcff69") +
      paint("M63 85L76 89L78 103L64 96Z", "#009971") +
      line("M60 76L64 67M54 79L51 79", white, 4) +
      glint(67, 31, 15, lemon) +
      glint(49, 47, 6) +
      glint(96, 20, 11),
  );
}

function bell() {
  return turn(
    -14,
    oval(64, 25, 18, 17, gold, ink) +
      oval(64, 25, 8, 8, ink) +
      line("M51 24Q52 14 65 13", white, 4) +
      cut("M33 41Q64 24 95 41L112 95Q63 85 16 95Z", gold) +
      paint("M75 39Q85 39 92 44L105 88H85Z", "#ce4e1f") +
      paint("M37 43L53 38L46 85L27 88Z", "#fff886") +
      line("M41 47L36 60", white, 5) +
      cut("M25 68Q64 53 103 68L106 80Q66 66 22 80Z", red) +
      line("M35 69L52 66", "#ffbf77", 3) +
      cut(
        "M13 91C19 77 107 77 115 91Q122 106 99 109Q64 113 29 109Q8 108 13 91Z",
        gold,
      ) +
      oval(64, 101, 46, 9, "#712234", ink) +
      oval(64, 108, 14, 13, "#312963", ink) +
      oval(60, 104, 5, 4, "#bbdfff") +
      line("M21 92Q33 86 73 86", lemon, 4) +
      line(
        "M12 40L21 49M5 57L16 61M104 29L114 18M109 42L121 36",
        "#ffea50",
        6,
      ) +
      glint(45, 46, 10),
  );
}

function corn() {
  // Rows taper toward the tip. Alternate warm and pale kernels to separate
  // them without the dark crosshatching that reads as a grid at HUD size.
  const rows = [2, 3, 4, 4, 4, 4, 4, 3];
  const kernels = rows
    .map((count, row) =>
      Array.from({ length: count }, (_, i) => {
        const x = 64 + (i - (count - 1) / 2) * 12,
          y = 13 + row * 11 + (i === 0 ? 1 : 0);
        return (
          `<g transform="translate(${x} ${y})">` +
          cut(
            "M-7-1Q-7-7 0-7Q7-7 7-1V4Q6 7 0 7Q-7 7-7 3Z",
            i > 1 ? "#ffba05" : gold,
          ) +
          paint("M-5 0Q-5-6 3-4L1-1Z", i === 0 ? white : lemon) +
          "</g>"
        );
      }).join(""),
    )
    .join("");
  return turn(
    37,
    cut("M41 29Q45 7 64 6Q83 7 87 29L90 93L38 93Z", gold) +
      `<g stroke="#cc5e05" stroke-width="1.8">${kernels}</g>` +
      cut("M54 98Q66 105 45 116L67 125L79 97Z", "#55c827") +
      cut(
        "M54 105C73 78 58 62 112 43C93 60 110 90 81 100Q69 107 54 105Z",
        green,
      ) +
      line("M70 98Q89 81 92 67", "#deff52", 4) +
      cut("M75 106Q28 113 28 80L30 58Q31 48 15 42C60 44 46 92 75 106Z", green) +
      paint("M31 54Q50 66 53 94Q42 69 31 54Z", "#e7ff63") +
      line("M39 83Q41 93 52 97", "#008455", 3) +
      glint(50, 32, 11),
  );
}

function twister() {
  const wind = "url(#wind)";
  return (
    cut(
      "M34 79L74 76Q80 89 59 99Q66 112 28 121Q42 108 41 103L31 105Q21 100 38 92Z",
      wind,
    ) +
    line("M34 98L61 91", white, 3) +
    cut(
      "M23 55L94 47Q124 68 71 85L82 87Q73 98 36 91L44 86Q11 79 23 55Z",
      wind,
    ) +
    line("M26 73Q48 86 81 70M73 85L48 88", white, 4) +
    cut("M15 34L105 24Q136 54 93 65Q102 72 57 75Q4 78 12 46Z", wind) +
    line("M15 53C16 63 54 72 98 54", white, 5) +
    cut("M10 42C-8 3 114-6 121 30Q125 50 72 57L78 51C50 63 3 54 10 42Z", wind) +
    oval(63, 25, 45, 12, "#7446d7", ink) +
    paint("M24 27Q62 16 103 25Q65 38 24 27Z", "#46cdff") +
    line("M13 39Q32 54 74 42M82 40L99 35", white, 4) +
    cut("M95 67L78 93L89 91L72 121L115 84L101 85L116 66Z", gold) +
    line("M100 73L91 84", white, 3) +
    glint(30, 18, 12) +
    glint(17, 82, 8, lemon)
  );
}

function pepper() {
  return (
    cut(
      "M68 103C22 111 6 74 6 49L27 69Q11 39 49 9L53 42Q62 22 91 8Q76 42 84 50L104 30Q101 74 83 85Z",
      amber,
    ) +
    paint(
      "M43 94Q29 82 26 71L42 73L46 39L60 55L78 27L77 76L93 57Q77 106 43 94Z",
      lemon,
    ) +
    cut(
      "M36 50C46 29 82 39 83 68C83 88 94 98 121 88C99 128 51 120 39 89Q27 69 36 50Z",
      red,
    ) +
    paint(
      "M43 59C52 80 55 113 109 96C89 110 72 116 58 103Q34 84 43 59Z",
      "#ff5522",
    ) +
    line("M53 58Q65 54 71 69M73 77L76 83", "#fff3c4", 6) +
    cut(
      "M27 51Q31 36 44 37Q32 25 16 28L19 13Q41 12 53 34Q68 30 75 42L57 45L46 60L43 49Z",
      green,
    ) +
    line("M24 19Q37 20 44 28", lemon, 4) +
    glint(102, 65, 10, lemon) +
    glint(112, 51, 5, white)
  );
}

function magnet() {
  return (
    turn(
      40,
      cut(
        "M18 22H48V70C48 92 80 92 80 70V22H110V70C110 131 18 131 18 70Z",
        red,
      ) +
        paint("M23 47H34C32 84 38 97 54 103Q23 98 23 70Z", "#ff7552") +
        paint("M85 45H100V68Q100 97 70 98Q87 90 85 70Z", "#ff7447") +
        line("M26 47V69Q26 80 33 87M88 50V66", "#fff2bf", 4.5) +
        line("M48 106Q73 117 94 95", "#ff638e", 3.5) +
        cut("M18 19H48V43H18ZM80 19H110V43H80Z", ice) +
        paint("M26 22H34L25 40H20ZM91 22H101L91 40H82Z", white) +
        line("M20 22H45M83 22H107", white, 3) +
        paint("M55 9L62 27L66 21L73 28L65 5L61 11Z", "#ffef4e") +
        glint(28, 33, 10) +
        glint(98, 84, 9, "#ffdb33"),
      56,
      60,
    ) +
    cut("M8 17L34 18L25 26L36 41L9 32L17 26Z", gold) +
    cut("M86 93L120 89L111 100L119 111L92 105L101 99Z", gold)
  );
}

function pricklyPear() {
  function blossom(x, y) {
    return (
      `<g transform="translate(${x},${y})">` +
      cut(
        "M-5-10Q0-22 7-10Q21-11 13 1Q19 14 5 11Q-2 23-7 10Q-21 14-13 0Q-19-13-5-10Z",
        "url(#bloom)",
      ) +
      oval(0, 0, 6, 6, lemon) +
      glint(-6, -7, 4) +
      "</g>"
    );
  }
  return (
    cut(
      "M45 87Q17 87 11 54C3 29 32 21 48 49L64 66L81 49C93 16 129 23 117 56Q110 89 84 87Z",
      green,
    ) +
    line("M21 47Q20 60 31 68M108 47Q111 57 99 67", "#a7ff63", 6) +
    cut("M39 52L40 27L54 41L66 17L74 42L88 32L85 56Z", lemon) +
    cut(
      "M36 98L21 111L43 108L44 124L59 113H71L87 124L85 106L109 111L93 89Z",
      lemon,
    ) +
    oval(64, 78, 36, 41, green, ink) +
    line("M38 70Q40 52 56 48", "#deff73", 5) +
    line("M48 104Q63 116 80 102", "#00826a", 4) +
    oval(51, 72, 5.6, 8.5, ink) +
    oval(78, 72, 5.6, 8.5, ink) +
    oval(52, 69, 2.1, 2.1, white) +
    oval(79, 69, 2.1, 2.1, white) +
    oval(42, 84, 6, 3.8, "#ff8962") +
    oval(86, 84, 6, 3.8, "#ff8962") +
    line("M57 84Q64 94 72 84", ink, 4.6) +
    paint(
      "M14 66L3 68L13 57ZM114 66L125 68L116 57ZM50 98L57 99L54 106ZM75 103L79 96L83 100Z",
      lemon,
    ) +
    blossom(23, 24) +
    blossom(103, 22) +
    glint(37, 57, 7)
  );
}
function pumpkinBounce() {
  const rind = "url(#rind)";
  return turn(
    -8,
    cut("M56 42Q65 25 48 18L56 5Q76 5 73 37Z", green) +
      cut(
        "M62 40C8 16 1 57 10 91Q21 119 48 112Q63 123 80 113Q111 119 119 89Q130 20 75 35Z",
        rind,
      ) +
      oval(64, 76, 39, 39, rind, "#d44506", 4) +
      line("M54 40Q29 66 49 108M75 39Q97 66 80 110", "#e34704", 4) +
      cut("M63 37Q76 4 112 17Q101 42 63 37Z", green) +
      line("M68 33L98 22", "#039550", 3) +
      line("M22 62Q25 49 34 46M43 56Q48 44 55 44", lemon, 5) +
      paint(
        "M23 56Q38 67 56 64Q54 86 37 79Q28 76 23 56ZM103 55Q91 67 72 64Q75 86 92 79Q101 74 103 55Z",
        ink,
      ) +
      oval(43, 71, 5, 4, lemon) +
      oval(84, 71, 5, 4, lemon) +
      paint("M28 82Q65 97 100 82Q74 122 39 94Z", ink) +
      paint("M51 88L60 89L59 96L51 95ZM72 103L71 97H79L80 101Z", lemon) +
      glint(18, 72, 9),
  );
}
function mallet() {
  return turn(32, cut("M55 45H73V117H55Z", gold) +
    cut("M13 15H115V62H13Z", red) + cut("M20 13H34V64H20ZM94 13H108V64H94Z", chrome) +
    oval(64,38,16,16,gold) + glint(64,38,12));
}
function paintBalloon() {
  return turn(-13, cut("M60 90L49 118H81L69 90Z", green) +
    oval(64,54,45,49,"url(#bloom)") + oval(46,34,10,14,white) + glint(85,75,11));
}
function barrel() {
  return turn(-16, cut("M22 17H106Q119 68 106 111H22Q9 68 22 17Z", chrome) +
    cut("M17 22H111V35H17ZM17 89H111V102H17Z", gold) +
    oval(64,62,24,24,"url(#bloom)") + glint(64,62,18));
}
function splashPad() {
  return oval(64,86,58,26,chrome) + oval(64,75,53,23,green) +
    oval(64,76,32,13,white) + oval(64,51,13,24,"url(#wind)") +
    turn(-33,oval(41,28,9,15,chrome),41,28) + turn(35,oval(93,33,9,18,chrome),93,33);
}
function storm() {
  return cut("M29 78C-10 69 6 28 32 31C47-9 91 6 94 35C132 28 135 82 100 80Z","url(#wind)") +
    cut("M62 44L31 88H59L43 124L98 69H70L90 44Z", gold) + glint(41,32,12);
}
function mystery() {
  return turn(
    10,
    cut(
      "M20 49Q16 7 65 7C116 7 126 55 82 72L79 84H51C46 63 57 57 72 49Q89 30 66 30Q52 30 51 49ZM50 92H80V118H50Z",
      gold,
    ) +
      line("M29 36Q36 12 66 15M58 74Q62 64 79 56M57 100H70", white, 5) +
      glint(88, 23, 10) +
      glint(34, 80, 8, lemon),
  );
}

// Same order as the item IDs in pickups.js, plus the mystery slot.
const symbols = [
  hay,
  mud,
  weed,
  cider,
  rooster,
  lucky,
  bell,
  corn,
  twister,
  pepper,
  magnet,
  pricklyPear,
  pumpkinBounce,
  mallet, paintBalloon, barrel, splashPad, storm,
  mystery,
];

export function itemIcons(root = document.querySelector("#item")) {
  const { style } = root;
  symbols.forEach((draw, index) => {
    const art = draw();
    const defs = Object.keys(gradients)
      .filter((name) => art.includes(`url(#${name})`))
      .map((name) => gradients[name])
      .join("");
    const svg = `<svg xmlns="http://www.w3.org/2000/svg" viewBox="-3 -3 134 134" stroke-linejoin="round" stroke-linecap="round">
      <defs>${defs}<g id="icon">${art}</g></defs>
      <use href="#icon" stroke="#fffce0" stroke-width="9"/>
      <use href="#icon" stroke="${ink}" stroke-width="5.5"/>
    </svg>`;
    style.setProperty(
      "--loot" + index,
      `url("data:image/svg+xml,${encodeURIComponent(svg)}")`,
    );
  });
}
