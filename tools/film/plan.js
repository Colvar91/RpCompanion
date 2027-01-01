// Der Schnittplan: Szenen und wichtige Augenblicke in Millisekunden. Die Musik (soundtrack.py) hat
// zwei Schläge je Sekunde, alle Schnitte liegen auf einem Schlag.

export const PLAN = [["hook", 4500], ["logo", 5500], ["write", 7000], ["tells", 5000], ["messenger", 4000], ["snooper", 6000], ["range", 5000],
  ["people", 4000], ["names", 5000], ["adverts", 3000], ["commands", 3000], ["save", 3000], ["look", 4000], ["end", 7000]];

export const START = {};
export let LENGTH = 0;
for (const [name, length] of PLAN) { START[name] = LENGTH; LENGTH += length; }

/** So lange vor der Szene beginnt das Umblättern. */
export const LEAD = 420;
/** So lange nach Beginn der Szene beginnt die Stimme. */
export const VOICE = 200;

/** Augenblicke, gezählt ab Beginn der Szene, an denen Kulisse, Fenster, Stimme und Ton zusammenspielen. */
export const MARK = {
  hook: { limit: 1750, lift: 3650 },
  write: { type: 750, press: 4150, join: 4750 },
  tells: { mention: 1550, tab: 2800, click: 3300 },
  messenger: { first: 450, second: 1750 },
  snooper: { lock: 1600, open: 2050 },
  range: { shrink: 1150, done: 3100 },
  people: { open: 560, invite: 1050, block: 1500, plate: 2150, click: 2400 },
  names: { click: 2050, shot: 3750 },
  adverts: { sweep: 1300 },
  commands: { type: 350, pick: 1900 },
  save: { select: 350, copy: 1350 },
  look: { left: 700, middle: 2050 },
  end: { address: 1500, chips: 2500 },
};

/** Reichweite in Yalm während der Szene. */
const ease = t => { t = Math.min(1, Math.max(0, t)); return t < .5 ? 4 * t * t * t : 1 - (-2 * t + 2) ** 3 / 2; };
export const yalms = time => 20 - 13 * ease((time - MARK.range.shrink) / (MARK.range.done - MARK.range.shrink));
