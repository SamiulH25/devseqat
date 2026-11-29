(() => {
  "use strict";

  // ===================== REAL GAME AUDIO =====================
  const tracks = {
    theme: new Audio("assets/audio/theme.mp3"),
    battle: new Audio("assets/audio/battle.mp3"),
  };
  tracks.theme.loop = true;
  tracks.battle.loop = true;
  tracks.theme.volume = 0.42;
  tracks.battle.volume = 0.42;

  const sfx = {
    horn: new Audio("assets/audio/horn.mp3"),
    parry: new Audio("assets/audio/parry.mp3"),
  };
  sfx.horn.volume = 0.34;
  sfx.parry.volume = 0.30;

  let soundOn = false;
  let activeTrack = "theme";

  const audioToggle = document.getElementById("audioToggle");
  const audioLabel = document.getElementById("audioLabel");
  const heroSoundBtn = document.getElementById("heroSoundBtn");

  function playSfx(name) {
    if (!soundOn || !sfx[name]) return;
    try {
      const a = sfx[name].cloneNode();
      a.volume = sfx[name].volume;
      a.play().catch(() => {});
    } catch {}
  }

  function setSound(on, switchTrack) {
    soundOn = on;
    if (switchTrack) activeTrack = switchTrack;
    Object.entries(tracks).forEach(([k, a]) => {
      if (soundOn && k === activeTrack) {
        a.play().catch(() => {});
      } else {
        a.pause();
      }
    });
    audioToggle.setAttribute("aria-pressed", String(soundOn));
    audioLabel.textContent = soundOn ? (activeTrack === "theme" ? "Score: Theme" : "Score: Battle") : "Score: Off";
    if (heroSoundBtn) {
      heroSoundBtn.querySelector("span").textContent = soundOn ? "Switch Track (Theme / Battle)" : "Hear the Original Score";
    }
  }

  audioToggle.addEventListener("click", () => {
    if (!soundOn) {
      setSound(true, "theme");
      playSfx("horn");
    } else if (activeTrack === "theme") {
      setSound(true, "battle");
      playSfx("parry");
    } else {
      setSound(false);
    }
  });

  heroSoundBtn.addEventListener("click", () => {
    if (!soundOn) {
      setSound(true, "theme");
      playSfx("horn");
    } else {
      setSound(true, activeTrack === "theme" ? "battle" : "theme");
      playSfx("parry");
    }
  });

  // ===================== HERO SLIDE SWITCHER =====================
  const heroSlides = Array.from(document.querySelectorAll(".hero-slide"));
  const heroTabs = Array.from(document.querySelectorAll(".scene-tab"));
  const heroCaption = document.getElementById("heroCaption");
  const heroCaptions = [
    "Actual in-game footage · Riding behind your shield wall before contact",
    "Actual in-game footage · Caparisoned lancers slamming head-on into crimson horse",
    "Actual in-game footage · Sky-Caller lightning splitting an enemy column mid-volley",
  ];
  let heroIdx = 0;
  let heroTimer = null;

  function showHero(idx) {
    heroIdx = idx % heroSlides.length;
    heroSlides.forEach((el, i) => el.classList.toggle("active", i === heroIdx));
    heroTabs.forEach((btn, i) => btn.setAttribute("aria-pressed", String(i === heroIdx)));
    heroCaption.textContent = heroCaptions[heroIdx];
  }

  heroTabs.forEach((btn) => {
    btn.addEventListener("click", () => {
      showHero(Number(btn.dataset.hero));
      resetHeroTimer();
      playSfx("parry");
    });
  });

  function resetHeroTimer() {
    clearInterval(heroTimer);
    heroTimer = setInterval(() => showHero(heroIdx + 1), 6500);
  }
  resetHeroTimer();

  // ===================== FIELD <-> COMMAND COMPARISON SLIDER =====================
  const compareStage = document.getElementById("compareStage");
  const compareTop = document.getElementById("compareTop");
  const compareDivider = document.getElementById("compareDivider");
  let splitPct = 50;
  let draggingCompare = false;

  function setSplit(pct) {
    splitPct = Math.max(0, Math.min(100, pct));
    compareTop.style.clipPath = `inset(0 ${100 - splitPct}% 0 0)`;
    compareDivider.style.left = `${splitPct}%`;
    compareStage.setAttribute("aria-valuenow", String(Math.round(splitPct)));
  }

  function splitFromClientX(x) {
    const rect = compareStage.getBoundingClientRect();
    setSplit(((x - rect.left) / rect.width) * 100);
  }

  compareStage.addEventListener("pointerdown", (e) => {
    draggingCompare = true;
    compareStage.setPointerCapture(e.pointerId);
    splitFromClientX(e.clientX);
  });
  compareStage.addEventListener("pointermove", (e) => {
    if (draggingCompare) splitFromClientX(e.clientX);
  });
  compareStage.addEventListener("pointerup", () => { draggingCompare = false; });
  compareStage.addEventListener("keydown", (e) => {
    if (e.key === "ArrowLeft") { e.preventDefault(); setSplit(splitPct - 6); }
    if (e.key === "ArrowRight") { e.preventDefault(); setSplit(splitPct + 6); }
  });

  document.getElementById("btnViewFight").addEventListener("click", () => { setSplit(94); playSfx("parry"); });
  document.getElementById("btnViewSplit").addEventListener("click", () => { setSplit(50); playSfx("parry"); });
  document.getElementById("btnViewCmd").addEventListener("click", () => { setSplit(6); playSfx("horn"); });
  setSplit(50);

  // ===================== 7 REALMS + UNKEPT 360° WARRIOR SHOWCASE =====================
  function shieldSvg(cloth, trim, charge) {
    const shapes = {
      chevron: `<path d="M6 22l11-8 11 8v5l-11-8-11 8z" fill="${trim}"/>`,
      saltire: `<path d="M6 7l22 20M28 7L6 27" stroke="${trim}" stroke-width="4.5"/>`,
      bend: `<path d="M6 7l22 22" stroke="${trim}" stroke-width="5.5"/>`,
      sun: `<circle cx="17" cy="17" r="6" fill="${trim}"/><path d="M17 7v3M17 24v3M7 17h3M24 17h3M10 10l2 2M22 22l2 2M24 10l-2 2M12 22l-2 2" stroke="${trim}" stroke-width="2"/>`,
      fess: `<rect x="4" y="14" width="26" height="6" fill="${trim}"/>`,
      pale: `<rect x="14" y="3" width="6" height="32" fill="${trim}"/>`,
      cross: `<rect x="14.5" y="4" width="5" height="30" fill="${trim}"/><rect x="5" y="14" width="24" height="5" fill="${trim}"/>`,
      crown: `<path d="M8 23l2-10 4 4 3-6 3 6 4-4 2 10z" fill="${trim}"/>`,
    };
    return `<svg viewBox="0 0 34 40" aria-hidden="true">
      <defs><clipPath id="sc-${charge}-${cloth.slice(1)}"><path d="M3 3h28v18l-5 10-9 6-9-6-5-10z"/></clipPath></defs>
      <path d="M3 3h28v18l-5 10-9 6-9-6-5-10z" fill="${cloth}"/>
      <g clip-path="url(#sc-${charge}-${cloth.slice(1)})">${shapes[charge] || ""}</g>
      <path d="M3 3h28v18l-5 10-9 6-9-6-5-10z" fill="none" stroke="${trim}" stroke-width="2.2"/>
    </svg>`;
  }

  const REALMS = [
    {
      id: "brevon",
      short: "Brevon",
      name: "Kingdom of Brevon",
      subcultures: "Crownlanders · Marchers · Bayfolk",
      cloth: "#365eb0", dark: "#1e326c", trim: "#e6dab2", ui: "#70a0ff", charge: "chevron",
      flavour: "\"Four river-duchies hammered into one crown. Blue roofs, quiet bells, and heavy lances that guard noble blood.\"",
      order: "Order of the Silver Lily",
      creed: "\"Never leave a wounded brother on the field.\"",
      magic: "The Vigil · Lectors & Magisters",
      magicNote: "Faith asks through vows, dawn light and saints' relics.",
      style: "Heavy plate infantry, crossbows, billhooks and shock lancers.",
      ladderLabel: "Brevon Heavy Horse & Foot Progression (Tier I → Tier VI)",
      ladder: [
        ["I", "Brevon Fyrd"], ["II", "Manor Foot"], ["III", "Men-at-Arms"],
        ["IV", "Ironguard"], ["V", "Paladins"], ["VI", "Paladin Knights"],
      ],
      units: [
        { id: "paladin_knights", name: "Paladin Knights", tier: "TIER VI · HEAVY HORSE", gear: "Pennon Lance · Full Plate · Royal Destrier", spin: true },
        { id: "iron_legionaries", name: "Iron Legionaries", tier: "TIER VI · HEAVY FOOT", gear: "Longsword · Full Plate · Heater Shield", spin: false },
        { id: "men_at_arms", name: "Men-at-Arms", tier: "TIER III · VETERAN", gear: "Sword · Mail Hauberk · Nasal Helm", spin: false },
        { id: "brevon_fyrd", name: "Brevon Fyrd", tier: "TIER I · LEVY", gear: "Hand Axe · Wool Tunic · Round Shield", spin: false },
      ],
    },
    {
      id: "vespra",
      short: "Vespra",
      name: "Vespra Compact",
      subcultures: "Vesprans · Cragfolk",
      cloth: "#ac302a", dark: "#621a1c", trim: "#deb248", ui: "#ec5846", charge: "saltire",
      flavour: "\"Walled patrician cities that scheme in peace and hire Crimson Crones out of the hill-caves when war turns ugly.\"",
      order: "Brotherhood of the Red Rose",
      creed: "\"A challenge is never refused; every foe is met in person.\"",
      magic: "Hedge-Witches & Crimson Crones",
      magicNote: "Craft pulled from hill-caves — curses, wildfire and dread.",
      style: "Two-handed greatswords, halberds, longbows and iron cataphracts.",
      ladderLabel: "Vespra Greatsword Ladder (Tier I → Tier VI)",
      ladder: [
        ["I", "Civic Militia"], ["II", "Ward Swords"], ["III", "Greatswords"],
        ["IV", "Zweihanders"], ["V", "Blademasters"], ["VI", "Grand Blademasters"],
      ],
      units: [
        { id: "grand_blademasters", name: "Grand Blademasters", tier: "TIER VI · GREATSWORD", gear: "Flamberge · Plate Armour · Crimson Plume", spin: true },
        { id: "iron_cataphracts", name: "Iron Cataphracts", tier: "TIER VI · SHOCK HORSE", gear: "Heavy Lance · Full Plate · Cataphract Steed", spin: false },
      ],
    },
    {
      id: "skar",
      short: "Skar",
      name: "The Skarlands",
      subcultures: "Fjordmen · Holtmen",
      cloth: "#2e684a", dark: "#183a2a", trim: "#e2e4dc", ui: "#60c88c", charge: "bend",
      flavour: "\"Timber halls, dragon-prowed hulls, and Jarls who rule only while their raids bring back silver and grain.\"",
      order: "The Wolfsworn",
      creed: "\"The pack eats together. Who leaves the pack is prey.\"",
      magic: "The Old Names · Galdr-Masters",
      magicNote: "Rune-singers calling frost, wind and beast-temper from standing stones.",
      style: "Bearded axes, round shields, glaives and relentless flank shock.",
      ladderLabel: "Skar Huscarl Ladder (Tier I → Tier VI)",
      ladder: [
        ["I", "Clansmen"], ["II", "Axemen"], ["III", "Huscarls"],
        ["IV", "Varangians"], ["V", "Einherjar"], ["VI", "Thane Champions"],
      ],
      units: [
        { id: "einherjar", name: "Einherjar", tier: "TIER V · DANE AXE", gear: "Dane Axe · Fur Mantle · Horned Spangenhelm", spin: true },
        { id: "dragon_glaives", name: "Dragon Glaives", tier: "TIER VI · POLEARM", gear: "War Glaive · Heavy Scale · Fur Trim", spin: false },
      ],
    },
    {
      id: "qadir",
      short: "Qadir",
      name: "Emirates of Qadir",
      subcultures: "Qadiri · Rimal · Marenites",
      cloth: "#ce8028", dark: "#7c4614", trim: "#f6e8be", ui: "#f4a046", charge: "sun",
      flavour: "\"The oldest unbroken civilization on Roven — oasis libraries, glassworks, and gilded household mamluks.\"",
      order: "Order of the Burning Falcon",
      creed: "\"Strike fast, and never at a man's back.\"",
      magic: "The High Sun · Star-Readers",
      magicNote: "Mathematical solar craft bending heat-haze and blinding fire.",
      style: "Javelin skirmishers, fast desert riders, composite bows and armoured mamluks.",
      ladderLabel: "Qadir Mamluk Ladder (Tier I → Tier VI)",
      ladder: [
        ["I", "Camel Scouts"], ["II", "Desert Riders"], ["III", "Oasis Horse"],
        ["IV", "Mamluks"], ["V", "Sun Lancers"], ["VI", "Emir's Mamluks"],
      ],
      units: [
        { id: "emir_mamluks", name: "Emir's Mamluks", tier: "TIER VI · HEAVY CAVALRY", gear: "Scimitar · Lamellar Plate · Gilded Destrier", spin: true },
      ],
    },
    {
      id: "naryn",
      short: "Naryn",
      name: "Naryn Khaganate",
      subcultures: "Free Banners · Saltmen",
      cloth: "#28828c", dark: "#144a50", trim: "#ecd678", ui: "#50c4ce", charge: "fess",
      flavour: "\"Endless grass and painted felt yurts. A Noyan's wealth is his herds, his riders, and his share of plunder.\"",
      order: "Sworn of the Eternal Sky",
      creed: "\"The oath binds beyond death.\"",
      magic: "The Wide Sky · Sky-Callers",
      magicNote: "Steppe drummers summoning lightning and storms across the plain.",
      style: "Horse archers first, feigned retreats, recurve volleys and heavy steppe lancers.",
      ladderLabel: "Naryn Kheshig Ladder (Tier I → Tier VI)",
      ladder: [
        ["I", "Herd Riders"], ["II", "Steppe Outriders"], ["III", "Steppe Bows"],
        ["IV", "Kheshig Riders"], ["V", "Noyan Bows"], ["VI", "Kheshig"],
      ],
      units: [
        { id: "kheshig", name: "Kheshig", tier: "TIER VI · HORSE ARCHER", gear: "Recurve Bow · Lamellar Armour · Steppe Horse", spin: true },
      ],
    },
    {
      id: "brinemere",
      short: "Brinemere",
      name: "League of Brinemere",
      subcultures: "Brinemen · Fenmen · Bayfolk",
      cloth: "#6e4096", dark: "#3e225a", trim: "#d8dce4", ui: "#aa78dc", charge: "pale",
      flavour: "\"Born from a defaulted royal loan. The guilds locked the causeways, hired pike blocks, and dared Brevon to collect.\"",
      order: "The Lantern Company",
      creed: "\"A contract is holy. A broken one is death.\"",
      magic: "Arsenal · Guild Alchemists",
      magicNote: "Fire-pots, Greek fire and choking smoke screens from the Arsenal.",
      style: "Hedgehogs of 2.7m pikes, pavise crossbows, and disciplined condottieri.",
      ladderLabel: "Brinemere Pike Ladder (Tier I → Tier VI)",
      ladder: [
        ["I", "Charter Watch"], ["II", "Arsenal Spears"], ["III", "League Pikes"],
        ["IV", "Guild Pikes"], ["V", "Marsh Wardens"], ["VI", "Doge's Pikes"],
      ],
      units: [
        { id: "doge_pikes", name: "Doge's Pikes", tier: "TIER VI · HEAVY PIKE", gear: "2.7m Pike · Full Plate · Royal Plume", spin: true },
        { id: "pavisiers", name: "Pavisiers", tier: "TIER IV · CROSSBOW", gear: "Heavy Crossbow · Pavise Shield · Mail", spin: false },
      ],
    },
    {
      id: "tarn",
      short: "Tarn",
      name: "Chapter of Tarn",
      subcultures: "The Sworn · Pass-Wardens",
      cloth: "#dcdad2", dark: "#96928c", trim: "#961e1c", ui: "#f0eee6", charge: "cross",
      flavour: "\"Grey cloaks, no gold, no chains, no Craft. They hold the Tarn Pass and ride whenever old barrows wake.\"",
      order: "Knights of Tarn",
      creed: "\"The grey light over all; no craft, no chains.\"",
      magic: "The Vigil · Saints Militant",
      magicNote: "Strict battle-chaplains wielding pure Faith and undead-breaking wards.",
      style: "Unbreakable heavy infantry brothers, arbalests and shock knight-brothers.",
      ladderLabel: "Chapter Brotherhood Ladder (Tier I → Tier VI)",
      ladder: [
        ["I", "Lay Brothers"], ["II", "Chapter Foot"], ["III", "Order Sergeants"],
        ["IV", "Sun Brothers"], ["V", "Ashen Brothers"], ["VI", "Sun Templars"],
      ],
      units: [
        { id: "sun_templars", name: "Sun Templars", tier: "TIER VI · SWORN FOOT", gear: "Longsword · Plate & Surcoat · Heater Shield", spin: true },
        { id: "ashen_knights", name: "Ashen Knights", tier: "TIER VI · KNIGHT-BROTHER", gear: "Heavy Lance · Full Plate · Chapter Charger", spin: false },
      ],
    },
    {
      id: "unkept",
      short: "Unkept",
      name: "The Unkept & Hollow Crown",
      subcultures: "Hidden 8th Order · Crag Monsters · Barrow-Dead",
      cloth: "#262034", dark: "#120f1a", trim: "#c79cff", ui: "#c79cff", charge: "crown",
      hollow: true,
      flavour: "\"Something older than the realms still sleeps in the Spine — and knights in black who burned through the Wall with Black Flame.\"",
      order: "The Hollow Crown (Hidden)",
      creed: "\"Power is owed to whoever takes it.\"",
      magic: "Black Flame & Barrow Necromancy",
      magicNote: "Universally hated across Roven. Wakes when battlefields go unburied.",
      style: "Apex monsters, flying wyrms, 2,000-HP Stonebacks and cursed knights.",
      ladderLabel: "Dread Roster (39 Wild & Undead Creatures)",
      ladder: [
        ["II", "Warg-Kobs"], ["IV", "Crag-Bears"], ["V", "Stonebacks"],
        ["VI", "Crag-Wyrms"], ["VI", "Barrow King"], ["VI", "Hollow Lords"],
      ],
      units: [
        { id: "hollow_lords", name: "Lords of the Hollow Crown", tier: "TIER VI · BLACK FLAME", gear: "Greatsword · Blackened Iron Crown & Plate", spin: true },
        { id: "wyvern", name: "Crag-Wyrm", tier: "TIER VI · FLYING APEX", gear: "1,100 HP · Swooping Strikes · Winged Terror", spin: true },
        { id: "troll", name: "Stoneback Troll", tier: "TIER V · BREAKER", gear: "2,000 HP · Iron-Bound Club · Line Shatterer", spin: true },
        { id: "barrow_king", name: "Barrow King", tier: "TIER VI · UNQUIET", gear: "950 HP · Ancient Plate & Greatsword", spin: true },
        { id: "bear", name: "Crag-Bear", tier: "TIER IV · WILD BEAST", gear: "460 HP · Heavy Mauling Charge", spin: false },
        { id: "goblin_wolf_rider", name: "Warg-Kobs", tier: "TIER II · RAIDER", gear: "Spear · Mounted Warg Pack", spin: false },
      ],
    },
  ];

  const realmTabsEl = document.getElementById("realmTabs");
  const pedestalViewport = document.getElementById("pedestalViewport");
  const pedestalImg = document.getElementById("pedestalImg");
  const pedestalUnitName = document.getElementById("pedestalUnitName");
  const pedestalTier = document.getElementById("pedestalTier");
  const angleDotsEl = document.getElementById("angleDots");
  const unitStripEl = document.getElementById("unitStrip");
  const spinAutoBtn = document.getElementById("spinAuto");
  const spinPrevBtn = document.getElementById("spinPrev");
  const spinNextBtn = document.getElementById("spinNext");

  let activeRealm = REALMS[0];
  let activeUnit = activeRealm.units[0];
  let angleIdx = 1;
  let autoSpin = true;
  let spinTimer = null;

  // Render realm tabs
  REALMS.forEach((r) => {
    const btn = document.createElement("button");
    btn.type = "button";
    btn.className = "realm-tab" + (r.hollow ? " hollow-tab" : "");
    btn.style.setProperty("--rt-ui", r.ui);
    btn.setAttribute("role", "tab");
    btn.setAttribute("aria-pressed", String(r.id === activeRealm.id));
    btn.innerHTML = `${shieldSvg(r.cloth, r.trim, r.charge)}<span>${r.short}</span>`;
    btn.addEventListener("click", () => {
      selectRealm(r);
      playSfx("parry");
    });
    realmTabsEl.appendChild(btn);
  });

  // Render 6 angle dots
  for (let i = 0; i < 6; i++) {
    const dot = document.createElement("i");
    angleDotsEl.appendChild(dot);
  }
  const angleDots = Array.from(angleDotsEl.children);

  function updateSprite() {
    const v = activeUnit.spin ? angleIdx : 1;
    pedestalImg.src = `assets/troops/${activeUnit.id}_v${v}.png`;
    pedestalImg.alt = `${activeUnit.name} rendered in-game sprite`;
    pedestalUnitName.textContent = activeUnit.name.toUpperCase();
    pedestalTier.textContent = activeUnit.tier;
    document.getElementById("realmGear").textContent = activeUnit.gear;
    angleDots.forEach((d, i) => d.classList.toggle("on", i === v));
    spinPrevBtn.disabled = !activeUnit.spin;
    spinNextBtn.disabled = !activeUnit.spin;
    spinAutoBtn.disabled = !activeUnit.spin;
  }

  function selectUnit(u) {
    activeUnit = u;
    angleIdx = 1;
    Array.from(unitStripEl.children).forEach((b, i) => {
      b.setAttribute("aria-pressed", String(activeRealm.units[i].id === u.id));
    });
    updateSprite();
  }

  function selectRealm(r) {
    activeRealm = r;
    document.documentElement.style.setProperty("--realm-ui", r.ui);
    document.documentElement.style.setProperty("--realm-cloth", r.cloth);
    document.documentElement.style.setProperty("--realm-dark", r.dark);
    document.documentElement.style.setProperty("--realm-trim", r.trim);

    Array.from(realmTabsEl.children).forEach((b, i) => {
      b.setAttribute("aria-pressed", String(REALMS[i].id === r.id));
    });

    document.getElementById("realmShieldLg").innerHTML = shieldSvg(r.cloth, r.trim, r.charge);
    document.getElementById("realmTitle").textContent = r.name;
    document.getElementById("realmSubcultures").textContent = r.subcultures;
    document.getElementById("realmFlavour").textContent = r.flavour;
    document.getElementById("realmOrder").innerHTML = `${r.order}<small>${r.creed}</small>`;
    document.getElementById("realmMagic").innerHTML = `${r.magic}<small>${r.magicNote}</small>`;
    document.getElementById("realmStyle").textContent = r.style;
    document.getElementById("ladderLabel").textContent = r.ladderLabel;

    const ladderEl = document.getElementById("realmLadder");
    ladderEl.innerHTML = r.ladder.map(([t, n], i) =>
      `<div class="ladder-step${i === r.ladder.length - 1 ? " top" : ""}"><b>${t}</b><span>${n}</span></div>`
    ).join("");

    unitStripEl.innerHTML = "";
    r.units.forEach((u, idx) => {
      const b = document.createElement("button");
      b.type = "button";
      b.className = "unit-chip";
      b.textContent = u.name + (u.spin ? " · 360°" : "");
      b.setAttribute("aria-pressed", String(idx === 0));
      b.addEventListener("click", () => {
        selectUnit(u);
        playSfx("parry");
      });
      unitStripEl.appendChild(b);
    });

    selectUnit(r.units[0]);
  }

  // Drag-to-rotate on pedestal
  let dragStartX = null;
  pedestalViewport.addEventListener("pointerdown", (e) => {
    if (!activeUnit.spin) return;
    dragStartX = e.clientX;
    autoSpin = false;
    spinAutoBtn.setAttribute("aria-pressed", "false");
    pedestalViewport.setPointerCapture(e.pointerId);
  });
  pedestalViewport.addEventListener("pointermove", (e) => {
    if (dragStartX === null || !activeUnit.spin) return;
    const dx = e.clientX - dragStartX;
    if (Math.abs(dx) >= 28) {
      angleIdx = (angleIdx + (dx > 0 ? 1 : 5)) % 6;
      dragStartX = e.clientX;
      updateSprite();
    }
  });
  pedestalViewport.addEventListener("pointerup", () => { dragStartX = null; });

  spinPrevBtn.addEventListener("click", () => {
    if (!activeUnit.spin) return;
    autoSpin = false;
    spinAutoBtn.setAttribute("aria-pressed", "false");
    angleIdx = (angleIdx + 5) % 6;
    updateSprite();
  });
  spinNextBtn.addEventListener("click", () => {
    if (!activeUnit.spin) return;
    autoSpin = false;
    spinAutoBtn.setAttribute("aria-pressed", "false");
    angleIdx = (angleIdx + 1) % 6;
    updateSprite();
  });
  spinAutoBtn.addEventListener("click", () => {
    autoSpin = !autoSpin;
    spinAutoBtn.setAttribute("aria-pressed", String(autoSpin));
  });

  spinTimer = setInterval(() => {
    if (autoSpin && activeUnit.spin) {
      angleIdx = (angleIdx + 1) % 6;
      updateSprite();
    }
  }, 950);

  selectRealm(REALMS[0]);

  // ===================== NAMED MEN ROLL =====================
  const NAMED_MEN = [
    {
      name: "Cuddy the Patient",
      short: "Cuddy",
      portrait: "assets/portraits/fyrd_lad.png",
      role: "Brevon Fyrd · Age 24 · 17 Battles · 10 Kills",
      deed: "Known for: Stood when half the company fell. Senior man of Fallowby Shields. Kin to Hodge Wolfsbane.",
      quote: "\"When do we march, captain? The new lads are steady.\"",
      tags: ["Mention", "Arm From Vault", "Knight On Field", "Send Home"],
      fallen: false,
    },
    {
      name: "Wulfgar Ironhand",
      short: "Wulfgar",
      portrait: "assets/portraits/sergeant_old.png",
      role: "Sergeant · Men-at-Arms · 19 Battles · 31 Kills",
      deed: "Known for: First over the wall at Corwen. Earned Household Companion status after 15 battles.",
      quote: "\"Give me the left wing. The crimson horse won't turn us twice.\"",
      tags: ["Lead Division", "Household Hero", "Steady Temper"],
      fallen: false,
    },
    {
      name: "Ysabeau of Redwater",
      short: "Ysabeau",
      portrait: "assets/portraits/red_lady.png",
      role: "Border Crossbow · 11 Battles · 24 Kills",
      deed: "Known for: Brought down a Skar Jarl's charger at eighty paces in pouring rain.",
      quote: "\"Two bolts left and dry string. Point me at their banner.\"",
      tags: ["Mention", "Promote To Arbalest", "Rival: Wulfgar"],
      fallen: false,
    },
    {
      name: "† Hodge Wolfsbane",
      short: "† Hodge",
      portrait: "assets/portraits/brevon_vet.png",
      role: "Fell at the Battle of Harrow Ford · Day 81 · 8 Battles",
      deed: "Killed 6 against the Red Lances before going down. Left behind: Cuddy the Patient. Stone cairn raised at Harrow Ford.",
      quote: "Kept forever in The Book of the Fallen. Every year on Day 81, the company stops to remember.",
      tags: ["Book of the Fallen", "Cairn On Map", "Avenged"],
      fallen: true,
    },
  ];

  const rollRosterEl = document.getElementById("rollRoster");
  const manCardEl = document.getElementById("manCard");

  function selectMan(idx) {
    const m = NAMED_MEN[idx];
    Array.from(rollRosterEl.children).forEach((b, i) => b.setAttribute("aria-pressed", String(i === idx)));
    manCardEl.classList.toggle("is-fallen", m.fallen);
    document.getElementById("manPortrait").src = m.portrait;
    document.getElementById("manName").textContent = m.name;
    document.getElementById("manRole").textContent = m.role;
    document.getElementById("manDeed").textContent = m.deed;
    document.getElementById("manQuote").textContent = m.quote;
    document.getElementById("manActions").innerHTML = m.tags.map((t) => `<span class="man-tag">${t}</span>`).join("");
  }

  NAMED_MEN.forEach((m, i) => {
    const b = document.createElement("button");
    b.type = "button";
    b.className = "portrait-btn" + (m.fallen ? " fallen-btn" : "");
    b.setAttribute("aria-pressed", String(i === 0));
    b.innerHTML = `<img class="pix" src="${m.portrait}" alt="${m.name}"><span>${m.short}</span>`;
    b.addEventListener("click", () => { selectMan(i); playSfx("parry"); });
    rollRosterEl.appendChild(b);
  });
  selectMan(0);

  // ===================== WORLD BIOME SWITCHER =====================
  const WORLD_VIEWS = {
    map: {
      img: "assets/shots/world-map.webp",
      eyebrow: "Strategic Sandbox · 163 Provinces",
      title: "March Across a Living Continent",
      desc: "Seven realms declare wars, sign truces, raid borders, and besiege rival cities on their own schedule. Sign mercenary contracts, raid caravans, clear monster lairs, or carve out a fief of your own.",
      bullets: [
        "163 provinces, 475 settlements, 144 ruins & shrines, and 27 coastal sea lanes.",
        "216 pieces of weapons, shields, helms, armour and warhorses sold across towns and castles.",
        "119 illustrated campaign & camp events that test your captain's temper and honour.",
      ],
    },
    desert: {
      img: "assets/shots/world-desert.webp",
      eyebrow: "Emirates of Qadir · Southern Sands",
      title: "Caravan Tracks & Snowmelt Oases",
      desc: "Cross the fortified Tarn Pass into rain-shadow badlands and red desert. Trade in spice ports along the Maren, hire gilded Mamluks, or chase Rimal desert raiders across the dunes.",
      bullets: [
        "Every province raises its own local culture's troops regardless of who currently holds the walls.",
        "Elite tier V–VI troops require a town of their culture — or foreign mercenary gold.",
        "Coastline harbours let your whole company book passage by ship down the sea lanes.",
      ],
    },
    taiga: {
      img: "assets/shots/world-taiga.webp",
      eyebrow: "The Skarlands · Northern Pines",
      title: "Deep Woods, Shrines & Ambush Country",
      desc: "Cold fjords, pine taiga and ancient standing stones where the Tide runs thick. Hunt monster lairs for jarls' bounties or ambush invading armies inside the trees.",
      bullets: [
        "Hidden sites dot the wilds: standing stones, barrows, healing springs, mines and hermits.",
        "Fighting near a Well of Power deepens the Tide for every caster on the field.",
        "Lords who want a monster gone from their lands reward you heavily when you clear the lair.",
      ],
    },
    dusk: {
      img: "assets/shots/street-dusk.webp",
      eyebrow: "Inside The Hold · Day, Dusk & Night",
      title: "Every Culture Builds Its Own Streets",
      desc: "Step inside any town, castle or village. Visit the Barracks to drill troops, the Market to compare weapons and armour piece by piece, the Tavern for companions, and the Keep's Hall to parley with lords.",
      bullets: [
        "Castles recruit noble esquires and sell high-grade kit; towns open elite training yards.",
        "Hold feasts in your own hall to mend alliances — or watch feuding lords quarrel at your table.",
        "Time of day and weather visibly transform every street scene.",
      ],
    },
    winter: {
      img: "assets/shots/street-winter.webp",
      eyebrow: "Four Seasons · Harsh Logistics",
      title: "Winter Punishes Bad Campaigns",
      desc: "When snow buries Roven, marches slow to a crawl and rations burn twice as fast. Garrison your men, pay your weekly upkeep, or watch hungry soldiers desert before spring.",
      bullets: [
        "Rations, pack horses, weekly wages and morale govern how far you can campaign.",
        "Unpaid or starved companies lose cohesion and bleed deserters into the roads.",
        "Campaigns flow across full 120-day years as lords age, marry, and pass their banners to heirs.",
      ],
    },
  };

  const worldTabs = Array.from(document.querySelectorAll(".world-tab"));
  const worldFrame = document.getElementById("worldFrame");

  function selectWorld(key) {
    const w = WORLD_VIEWS[key];
    worldTabs.forEach((b) => b.setAttribute("aria-pressed", String(b.dataset.world === key)));
    document.getElementById("worldImg").src = w.img;
    worldFrame.dataset.src = w.img;
    worldFrame.dataset.cap = `${w.title} — ${w.desc}`;
    document.getElementById("worldEyebrow").textContent = w.eyebrow;
    document.getElementById("worldTitle").textContent = w.title;
    document.getElementById("worldDesc").textContent = w.desc;
    document.getElementById("worldBullets").innerHTML = w.bullets.map((li) => `<li>${li}</li>`).join("");
  }

  worldTabs.forEach((b) => b.addEventListener("click", () => { selectWorld(b.dataset.world); playSfx("parry"); }));

  // ===================== CHOOSE YOUR ROAD (REAL DATA FROM origins.json) =====================
  const ORIGINS = [
    {
      name: "Disinherited Heir",
      perk: "Perk: Bannerman",
      desc: "The land was yours until your uncle bought the judge. Now you have a name, a grudge and men who remember your father.",
      line: "\"Three of your father's riders came with you. They want the land back.\"",
      stats: "STARTING BOON: BANNERMAN PERK · +10 LEADERSHIP · +3 MARCH SCOUTS · +10 RENOWN",
    },
    {
      name: "Hedge Knight",
      perk: "Perk: Mounted Lord",
      desc: "A knight with no land, only a horse, a name and a long road between tourneys.",
      line: "\"Heralds still know your arms from the lists.\"",
      stats: "STARTING BOON: MOUNTED LORD PERK · WAR COURSER · +15 RIDING · +25 RENOWN",
    },
    {
      name: "Sellsword",
      perk: "Perk: Quartermaster",
      desc: "Twelve years in other men's companies. You know what a soldier costs and how to make him cost less.",
      line: "\"Six of your old file signed on the day you raised your banner.\"",
      stats: "STARTING BOON: QUARTERMASTER PERK · +200 CROWNS · +6 MANOR FOOT · +10 ARMS",
    },
    {
      name: "Deserter",
      perk: "Perk: Ambusher",
      desc: "You walked away from a lord's war when it turned to murder. Nobody pays a deserter, so you are your own master now.",
      line: "\"You fly no realm's colours. Some lords have not forgotten whose you once wore.\"",
      stats: "STARTING BOON: AMBUSHER PERK · +250 CROWNS · +6 SHIRE BILLMEN · +10 TACTICS",
    },
  ];

  const originsGrid = document.getElementById("originsGrid");
  function selectOrigin(idx) {
    const o = ORIGINS[idx];
    Array.from(originsGrid.children).forEach((c, i) => c.setAttribute("aria-pressed", String(i === idx)));
    document.getElementById("originLine").textContent = o.line;
    document.getElementById("originStats").textContent = o.stats;
  }
  ORIGINS.forEach((o, i) => {
    const btn = document.createElement("button");
    btn.type = "button";
    btn.className = "origin-card";
    btn.setAttribute("aria-pressed", String(i === 0));
    btn.innerHTML = `<span class="origin-perk">${o.perk}</span><h3>${o.name}</h3><p>${o.desc}</p>`;
    btn.addEventListener("click", () => { selectOrigin(i); playSfx("horn"); });
    originsGrid.appendChild(btn);
  });
  selectOrigin(0);

  // ===================== LIGHTBOX GALLERY =====================
  const GALLERY = [
    { src: "assets/shots/hero-captain.webp", cap: "The Front Rank — Riding behind your plated shield wall before the lines meet." },
    { src: "assets/shots/hero-clash.webp", cap: "Heavy Contact — Caparisoned blue knights crashing head-on into crimson horse." },
    { src: "assets/shots/battle-command.webp", cap: "Command View (TAB) — Directing 1,500+ soldiers, officer divisions and formations from above." },
    { src: "assets/shots/battle-fight.webp", cap: "Field View — Directional steel, shields and banners from horseback." },
    { src: "assets/shots/magic-lightning.webp", cap: "The Tide — Lightning splitting a crimson column mid-volley." },
    { src: "assets/shots/beasts-wyvern.webp", cap: "The Unkept — A Crag-Wyrm diving over bowmen while a giant spider and cave bear hit the line." },
    { src: "assets/shots/siege-town.webp", cap: "Siegecraft — A walled Brevon town surrounded by rams, siege towers and camps." },
    { src: "assets/shots/camp-night.webp", cap: "The Camp — Named men gathered around their company fires at night." },
    { src: "assets/shots/book-fallen.webp", cap: "The Book of the Fallen — Every named soldier and captain lost, remembered forever." },
    { src: "assets/shots/world-map.webp", cap: "Roven — 163 provinces, 475 settlements, 7 warring realms." },
  ];

  const lightbox = document.getElementById("lightbox");
  const lbImg = document.getElementById("lbImg");
  const lbCap = document.getElementById("lbCap");
  let lbIdx = 0;

  function openLightbox(src, cap) {
    const found = GALLERY.findIndex((g) => g.src === src);
    if (found >= 0) {
      lbIdx = found;
    } else {
      GALLERY.push({ src, cap: cap || "" });
      lbIdx = GALLERY.length - 1;
    }
    renderLightbox();
    if (!lightbox.open) lightbox.showModal();
  }

  function renderLightbox() {
    const item = GALLERY[lbIdx];
    lbImg.src = item.src;
    lbCap.textContent = item.cap;
  }

  document.querySelectorAll(".js-zoom").forEach((el) => {
    el.addEventListener("click", () => openLightbox(el.dataset.src, el.dataset.cap));
  });
  document.getElementById("openGalleryBtn").addEventListener("click", () => openLightbox(GALLERY[0].src, GALLERY[0].cap));
  document.getElementById("lbPrev").addEventListener("click", () => { lbIdx = (lbIdx + GALLERY.length - 1) % GALLERY.length; renderLightbox(); });
  document.getElementById("lbNext").addEventListener("click", () => { lbIdx = (lbIdx + 1) % GALLERY.length; renderLightbox(); });
  document.getElementById("lbClose").addEventListener("click", () => lightbox.close());
  lightbox.addEventListener("click", (e) => { if (e.target === lightbox) lightbox.close(); });
  document.addEventListener("keydown", (e) => {
    if (!lightbox.open) return;
    if (e.key === "ArrowLeft") { lbIdx = (lbIdx + GALLERY.length - 1) % GALLERY.length; renderLightbox(); }
    if (e.key === "ArrowRight") { lbIdx = (lbIdx + 1) % GALLERY.length; renderLightbox(); }
  });

  // ===================== BUY / WISHLIST MODAL =====================
  const buyModal = document.getElementById("buyModal");
  const notifyForm = document.getElementById("notifyForm");
  const notifyMsg = document.getElementById("notifyMsg");

  document.querySelectorAll(".js-buy").forEach((b) => {
    b.addEventListener("click", () => {
      playSfx("horn");
      buyModal.showModal();
    });
  });
  document.getElementById("buyClose").addEventListener("click", () => buyModal.close());
  buyModal.addEventListener("click", (e) => { if (e.target === buyModal) buyModal.close(); });

  notifyForm.addEventListener("submit", (e) => {
    e.preventDefault();
    const email = document.getElementById("notifyEmail").value.trim();
    if (!email) return;
    playSfx("parry");
    notifyMsg.textContent = `SIGNED ON THE ROLL: ${email.toUpperCase()} — WE WILL SOUND THE HORN ON LAUNCH DAY.`;
    notifyForm.reset();
  });
})();
