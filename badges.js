// Enamel cup crests for the prairie, aviation and harbor series.
export function badge(id) {
  const motifs = [
    '<g fill="#ffcc29">' +
      Array.from(
        { length: 12 },
        (_, j) =>
          '<path transform="rotate(' +
          j * 30 +
          ' 40 38)" d="M40 9Q54 21 40 37Q26 21 40 9Z"/>',
      ).join("") +
      '</g><circle cx="40" cy="38" r="14" fill="#89341e" stroke="#ffe387" stroke-width="3"/><path fill="#ffcf45" d="m40 27 3 7 8 1-6 5 2 8-7-4-7 4 2-8-6-5 8-1Z"/>',
    '<g transform="rotate(29 40 38)"><path fill="#f8ffff" d="M37 18Q40 3 44 18L45 30 69 45V50L45 41 44 56 53 63V66L40 63 27 66V63L36 56 35 41 11 50V45L35 30Z"/><path fill="#23ddff" d="M40 15L45 37 68 48 43 41 40 62Z"/></g>',
    '<path fill="#ff78bd" d="M22 61V31H31V22H35V17H39L41 5 43 17H47V22H51V34H58V61Z"/><path fill="#fff2cc" d="M12 60V39H25V60H29V28H37V20H41V60H47V39H54V60H58V31H65V60Z"/><path fill="#071836" d="M14 63Q40 29 66 63Z"/><path stroke="white" stroke-width="3" fill="none" d="M10 61L24 50Q40 64 55 50L70 61M24 44V65M55 44V65"/>',
  ];
  return (
    '<svg class="crest" aria-hidden="true" viewBox="0 0 80 84"><path d="M40 3L76 17 71 53Q67 69 40 81Q13 69 9 53L4 17Z" fill="#0a1638" stroke="white" stroke-width="4"/><path d="M40 8L71 20 66 53Q62 64 40 75Q18 64 14 53L9 20Z" stroke="var(--tone)" fill="#123473" stroke-width="3"/>' +
    motifs[id] +
    "</svg>"
  );
}
