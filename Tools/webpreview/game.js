// Moonhouse - browser preview.
// A JavaScript port of the Unity game's rules (ItemDB, CropDB, DataManager, villagers, spirit,
// seasons of the heart, album...) using the same pixel art. Coordinates are Unity world units.
'use strict';

const ASSETS = /*__ASSETS__*/{};
const AUDIO = /*__AUDIO__*/{};   // S-1/S-2: sounds and gugak music (small mp3 copies of the game's files)
const IMG = {};
const CW = 1148, CH = 656;
const worldCanvas = document.getElementById('world');
const uiCanvas = document.getElementById('ui');
const wctx = worldCanvas.getContext('2d');
const ctx = uiCanvas.getContext('2d');
wctx.imageSmoothingEnabled = false;
ctx.imageSmoothingEnabled = false;
const FONT = '"Pixelify Sans", "Courier New", monospace';

// ------------------------------------------------------------------ data
const SEASONS = ['Winter', 'Spring', 'Summer', 'Autumn'];
const SEASON_COLOR = ['#c8d8ff', '#ffb6d0', '#9dff9d', '#ffc46a'];
const THRESH = [0, 35, 60, 85];   // F-0: each season's band of the heart (SeasonPacing.cs)
const PACE = { days: [13, 20, 20, 20], gain: 0.6, minRoom: 0.15 };
const paceTop = s => s >= 3 ? 100 : THRESH[s + 1];
const paceScale = (s, h) => PACE.gain * Math.max(PACE.minRoom, Math.min(1, (paceTop(s) - h) / (paceTop(s) - THRESH[s])));
const color01 = h => Math.max(0, Math.min(1, (h - 10) / 90));
const seasonDays = () => G.day - (G.story.seasonStart || 1);
const seasonClosed = (s, day) => s === 0 ? !!(G.story.rites && G.story.rites.boreumDone) && !w2On() : s === 1 ? !!(G.story.spring && G.story.spring.monaegiDone) : s === 2 ? !!(G.story.summer && G.story.summer.boknalDone) : !!(G.story.autumn && G.story.autumn.gimjangDone);   // F-1: spring closes on the rice planting
const ARRIVAL = [
  'The world is quiet and gray.',
  'The snow is melting. Little green shoots push through the ground. You can finally breathe again.',
  'Long, bright days. The fields hum with life, and so do you.',
  "Golden light over everything you've grown. This is what fruition feels like.",
];

const ITEMS = {};
const ORDER = [];
function reg(name, cat, o = {}) { ITEMS[name] = Object.assign({ name, cat, sell: 0, hunger: 0, thirst: 0, heart: 0 }, o); ORDER.push(name); }
reg('Hoe', 'Tool', { tool: 'hoe', tier: 1, desc: 'Till dirt into farmland.' });
reg('Fertile Hoe', 'Tool', { tool: 'hoe', tier: 2, desc: 'Tills 3 tiles at once.' });
reg('Watering Can', 'Tool', { tool: 'can', tier: 1, cap: 10, desc: 'Waters crops. Refill at the well.' });
reg('Copper Watering Can', 'Tool', { tool: 'can', tier: 2, cap: 25, desc: 'Waters 3 tiles at once.' });
reg('Scythe', 'Tool', { tool: 'scythe', desc: 'Harvests ripe crops around the target.' });
reg('Fishing Rod', 'Tool', { tool: 'rod', desc: 'Press E by the stream or the lake to fish.' });
reg('Carrot Seed', 'Seed', { sell: 5, crop: 'carrot' });
reg('Potato Seed', 'Seed', { sell: 15, crop: 'potato' });
reg('Corn Seed', 'Seed', { sell: 12, crop: 'corn' });
reg('Strawberry Seed', 'Seed', { sell: 20, crop: 'strawberry' });
reg('Sunflower Seed', 'Seed', { sell: 15, crop: 'sunflower' });
reg('Pumpkin Seed', 'Seed', { sell: 20, crop: 'pumpkin' });
reg('Carrot', 'Crop', { sell: 25, hunger: 10 });
reg('Potato', 'Crop', { sell: 80, hunger: 8 });
reg('Corn', 'Crop', { sell: 50, hunger: 12 });
reg('Strawberry', 'Crop', { sell: 120, hunger: 6, thirst: 4, heart: 1 });
reg('Sunflower', 'Crop', { sell: 90 });
reg('Pumpkin', 'Crop', { sell: 160, hunger: 10 });
reg('Apple', 'Food', { sell: 8, hunger: 20, thirst: 5 });
reg('Rice Cake', 'Food', { sell: 10, hunger: 40, desc: 'Chewy rice cake from the mill. Fills you up.' });
reg('Roasted Carrot', 'Food', { sell: 60, hunger: 35, heart: 2 });
reg('Baked Potato', 'Food', { sell: 110, hunger: 50, heart: 2 });
reg('Steamed Corn', 'Food', { sell: 130, hunger: 30, thirst: 35, heart: 3, desc: 'Corn steamed in its husk, sweet and salty. A taste of summer.' });
reg('Strawberry Jam', 'Food', { sell: 420, hunger: 20, heart: 6 });
reg('Grilled Fish', 'Food', { sell: 90, hunger: 40, heart: 2 });
reg('Carrot Pancake', 'Food', { sell: 250, hunger: 30, heart: 6, desc: "Grandma Boksun's recipe. Crisp at the edges, warm in the middle." });
reg('Pumpkin Porridge', 'Food', { sell: 320, hunger: 45, heart: 4, desc: 'Golden pumpkin porridge with little rice cake balls. Tastes like a good year.' });
reg('Minnow', 'Fish', { sell: 15 });
reg('Carp', 'Fish', { sell: 45 });
reg('Golden Koi', 'Fish', { sell: 300 });
reg('Wood', 'Resource', { sell: 2 });
reg('Stone', 'Resource', { sell: 5 });
reg('Old Boot', 'Resource', { sell: 1 });
reg('Sunshine Shard', 'Special', { sell: 100, desc: 'Use on a crop: it ripens golden.' });
reg("Earth's Breath", 'Special', { sell: 100, desc: 'Use on a crop: it grows by one day.' });
reg('Star Fragment', 'Special', { sell: 50, desc: 'The dokkaebi fire loves it (all four colors).' });
reg('Compost', 'Special', { sell: 0, desc: 'Rich compost from the heap. Spread it on a gray, hardened plot to bring it back to life.' });
// K-2: making sauces
reg('Soybeans', 'Resource', { sell: 5, desc: 'Dried soybeans for meju. Boil four at the agungi to make one.' });
reg('Salt', 'Resource', { sell: 2, desc: 'Coarse sea salt. Two go in each sauce jar.' });
reg('Azalea', 'Resource', { sell: 8, desc: 'Azalea blossoms from the back hill. For flower pancakes.' });   // F-1
reg('Rice Flour', 'Resource', { sell: 6, desc: 'Glutinous rice flour from the corner store.' });
reg('Azalea Hwajeon', 'Food', { sell: 70, hunger: 15, heart: 2, desc: 'Little rice pancakes with an azalea pressed into each. Spring on a plate.' });
reg('Pepper Seedling', 'Seed', { sell: 10, crop: 'pepper' });
reg('Red Pepper', 'Crop', { sell: 35, hunger: 2, desc: 'Ripe red chili. Dried in autumn, it becomes gochugaru.' });
reg('Cucumber Seedling', 'Seed', { sell: 8, crop: 'cucumber' });   // F-2c
reg('Cucumber', 'Crop', { sell: 22, hunger: 4, thirst: 12, desc: 'Prickly and cool. Eat it as is, or put four in a jar with two salt for oiji.' });
reg('Oiji', 'Food', { sell: 45, hunger: 8, heart: 1, desc: 'Cucumbers pickled under a stone. Wrinkled, salty, crunchy.' });
reg('Chilled Oiji Soup', 'Food', { sell: 150, hunger: 22, thirst: 45, heart: 4, desc: 'Sliced oiji in ice water with a little red pepper. Summer goes quiet for a minute.' });
reg('Barley Tea', 'Food', { sell: 10, thirst: 50, desc: 'Cold bottled barley tea from the corner store. Take it anywhere.' });   // W-1
reg('Homemade Barley Tea', 'Food', { sell: 10, thirst: 60, heart: 1, desc: 'Barley tea boiled at your own agungi, kept in an old glass bottle. Tastes like home.' });
reg('Roasted Barley', 'Resource', { sell: 4, desc: 'Roasted barley grains. Boil them at the agungi for barley tea.' });
reg('Songpyeon', 'Food', { sell: 60, hunger: 22, heart: 2, desc: 'Half-moon rice cakes steamed on pine needles. Yours look like ears.' });   // F-3a
reg('New Rice', 'Resource', { sell: 40, desc: "This year's rice, from the paddy you all planted." });
reg('Bowl of New Rice', 'Food', { sell: 90, hunger: 50, heart: 3, desc: "Just rice. New rice. It doesn't need anything else." });
reg('Kimchi', 'Food', { sell: 80, hunger: 14, heart: 2, desc: "This year's kimjang kimchi. It's got everybody's hands in it." });
// F-3c
reg('Cabbage Seedling', 'Seed', { sell: 8, crop: 'cabbage' });
reg('Napa Cabbage', 'Crop', { sell: 60, hunger: 6, desc: 'Heavy, with a yellow heart. Keep one for kimjang.' });
reg('Gochugaru', 'Resource', { sell: 60, desc: 'Chili powder, dried on your own mat in three days of sun.' });
reg('New Rice Tteok', 'Food', { sell: 40, hunger: 24, heart: 2, desc: 'New rice steamed between layers of red bean. Hold it and talk to a neighbor.' });
reg('Cabbage Doenjang Soup', 'Food', { sell: 150, hunger: 38, thirst: 15, heart: 4, desc: 'Autumn cabbage gone soft in doenjang broth. Sweet, if you wait for it.' });
reg('Kimchi Stew', 'Food', { sell: 200, hunger: 45, thirst: 8, heart: 5, desc: 'Kimchi, chili powder, and a pot that has been boiling a while. Needs no introduction.' });
reg('Fresh Meju', 'Special', { sell: 0, desc: 'A block of boiled, pounded soybeans. Hang it on the meju rack to dry.' });
reg('Dried Meju', 'Special', { sell: 40, desc: 'Meju dried in the winter wind. Put it in a sauce jar with 2 Salt.' });
reg('Doenjang', 'Resource', { sell: 60, desc: 'Soybean paste you made yourself.' });
reg('Ganjang', 'Resource', { sell: 50, desc: 'Soy sauce you made yourself.' });
reg('Doenjang Stew', 'Food', { sell: 180, hunger: 45, thirst: 10, heart: 5, desc: 'Doenjang, potato and carrot, bubbling in an earthen pot.' });
reg('Red Bean Porridge', 'Food', { sell: 0, hunger: 40, heart: 3, desc: 'Winter solstice porridge with little rice balls. One bowl for every house.' });
reg('Braised Potatoes', 'Food', { sell: 160, hunger: 35, heart: 3, desc: 'Potatoes braised sweet and salty in your own ganjang.' });
reg('Campfire', 'Station', { sell: 20, desc: 'Needed for cooking recipes.' });
// the forest (map stage 3)
reg('Mattock', 'Tool', { tool: 'mattock', desc: 'Digs out stumps, boulders and fallen logs.' });
reg('Acorn', 'Seed', { desc: 'Plant it in a forest clearing and water it for a few days.' });
reg('Wild Garlic', 'Food', { sell: 20, hunger: 6 });
reg('Fern Sprout', 'Food', { sell: 25, hunger: 8 });
reg('Morel', 'Food', { sell: 60, hunger: 10 });
reg('Spring Greens', 'Food', { sell: 90, hunger: 25, heart: 2 });
reg('Morel Soup', 'Food', { sell: 220, hunger: 35, thirst: 20, heart: 4 });
// the lake (map stage 4-1)
reg('Bluegill', 'Fish', { sell: 35 });
reg('Moonfin', 'Fish', { sell: 110 });
reg('Glassfish', 'Fish', { sell: 240 });
reg('Wild Raspberry', 'Food', { sell: 30, hunger: 5, thirst: 3, heart: 1 });
reg('Watercress', 'Food', { sell: 25, hunger: 6, thirst: 4 });
// Sunset Hill (map stage 4-2)
reg('Pear', 'Food', { sell: 70, hunger: 12, thirst: 8 });
reg('Persimmon', 'Food', { sell: 60, hunger: 12, desc: 'Hang it on the drying rack on Sunset Hill to make dried persimmons.' });
reg('Dried Persimmon', 'Food', { sell: 260, hunger: 18, heart: 3, desc: 'Chewy and sweet, dried slowly in the autumn wind.' });
const iconKey = n => 'Items/' + n.toLowerCase().replace(/'/g, '').replace(/ /g, '_');
const edible = n => { const d = ITEMS[n]; return d && d.cat !== 'Tool' && d.cat !== 'Seed' && (d.hunger > 0 || d.thirst > 0 || d.heart > 0); };
const canSell = n => { const d = ITEMS[n]; return d && d.cat !== 'Tool' && d.sell > 0; };
const inHotbar = n => ['Tool', 'Seed', 'Food', 'Crop', 'Fish', 'Special'].includes((ITEMS[n] || {}).cat);   // fish too (held to share or sell)
const sortKey = n => ({ Tool: 0, Seed: 1, Food: 2, Crop: 3, Fish: 4, Special: 5 }[ITEMS[n].cat] ?? 6) * 1000 + ORDER.indexOf(n);

const CROPS = {
  carrot: { harvest: 'Carrot', days: 3, regrow: 0, season: 0 },
  potato: { harvest: 'Potato', days: 4, regrow: 0, season: 0 },
  strawberry: { harvest: 'Strawberry', days: 6, regrow: 3, season: 1 },
  corn: { harvest: 'Corn', days: 5, regrow: 3, season: 2 },
  sunflower: { harvest: 'Sunflower', days: 5, regrow: 0, season: 2 },
  pumpkin: { harvest: 'Pumpkin', days: 6, regrow: 0, season: 3 },
  pepper: { harvest: 'Red Pepper', days: 7, regrow: 3, season: 1 },   // F-1
  cabbage: { harvest: 'Napa Cabbage', days: 7, season: 3 },   // F-3c
  cucumber: { harvest: 'Cucumber', days: 4, regrow: 2, season: 2, amount: 2 },   // F-2c
};

const SHOP = [['Soybeans', 12], ['Salt', 8], ['Barley Tea', 30], ['Roasted Barley', 15], ['Wood', 5], ['Carrot Seed', 10], ['Potato Seed', 40], ['Strawberry Seed', 50], ['Corn Seed', 30], ['Campfire', 50], ['Rice Cake', 20], ['Apple', 12]];
// five-day market (장날): every 5th day the lane fills with stalls, rare goods and an old farmer to haggle with
const MARKET_CYCLE = 5;
const isMarketDay = d => d > 0 && d % MARKET_CYCLE === 3;
const daysUntilMarket = d => { for (let i = 0; i < MARKET_CYCLE; i++) if (isMarketDay(d + i)) return i; return MARKET_CYCLE; };
const FAIR_STOCK = [['Compost', 30], ["Earth's Breath", 180], ['Sunshine Shard', 200]];
const HAGGLER = [2.6, -2.2];
const FAIR_STALLS = [[-1.6, -2.7, 1.0], [2.6, -3.0, 1.3], [-5.6, -2.6, 1.1]];
const ALIASES = { Bread: 'Rice Cake', 'Corn Soup': 'Steamed Corn', 'Carrot Cake': 'Carrot Pancake', 'Pumpkin Pie': 'Pumpkin Porridge' };

const RECIPES = [
  { out: 'Campfire', n: 1, req: [['Wood', 5], ['Stone', 2]] },
  { out: 'Fertile Hoe', n: 1, req: [['Hoe', 1], ["Earth's Breath", 1]] },
  { out: 'Copper Watering Can', n: 1, req: [['Watering Can', 1], ['Stone', 10], ['Wood', 5]], lock: 'recipe_copper_can' },
  { out: 'Mattock', n: 1, req: [['Wood', 5], ['Stone', 5]] },
  { out: 'Spring Greens', n: 1, req: [['Wild Garlic', 1], ['Fern Sprout', 1]], lock: 'forest_open' },
  { out: 'Morel Soup', n: 1, req: [['Morel', 2], ['Wild Garlic', 1]], station: 'Campfire', lock: 'forest_open' },
  { out: 'Azalea Hwajeon', n: 2, req: [['Rice Flour', 1], ['Azalea', 2]], station: 'Campfire' },   // F-1
  { out: 'Homemade Barley Tea', n: 3, req: [['Roasted Barley', 1], ['Wood', 1]], station: 'Agungi' },   // W-1
  { out: 'Chilled Oiji Soup', n: 1, req: [['Oiji', 1], ['Red Pepper', 1]], lock: 'howto_oiji' },   // F-2c
  { out: 'Bowl of New Rice', n: 1, req: [['New Rice', 1]], station: 'Campfire', lock: 'season_autumn' },   // F-3a
  { out: 'Cabbage Doenjang Soup', n: 1, req: [['Napa Cabbage', 1], ['Doenjang', 1]], station: 'Campfire', lock: 'season_autumn' },   // F-3c
  { out: 'Kimchi Stew', n: 1, req: [['Kimchi', 1], ['Gochugaru', 1]], station: 'Campfire', lock: 'season_autumn' },
  { out: 'Fresh Meju', n: 1, req: [['Soybeans', 4], ['Wood', 1]], station: 'Agungi' },
  { out: 'Doenjang Stew', n: 1, req: [['Doenjang', 1], ['Potato', 1], ['Carrot', 1]], station: 'Campfire' },
  { out: 'Braised Potatoes', n: 2, req: [['Potato', 2], ['Ganjang', 1]], station: 'Campfire' },
  { out: 'Roasted Carrot', n: 1, req: [['Carrot', 2], ['Wood', 1]], station: 'Campfire' },
  { out: 'Baked Potato', n: 1, req: [['Potato', 1], ['Wood', 1]], station: 'Campfire' },
  { out: 'Steamed Corn', n: 1, req: [['Corn', 2]], station: 'Campfire' },
  { out: 'Strawberry Jam', n: 1, req: [['Strawberry', 3]], station: 'Campfire' },
  { out: 'Carrot Pancake', n: 1, req: [['Carrot', 2], ['Potato', 1]], station: 'Campfire', lock: 'recipe_carrot_cake' },
  { out: 'Grilled Fish', n: 1, req: [['Minnow', 1], ['Wood', 1]], station: 'Campfire', lock: 'fishing' },
  { out: 'Grilled Fish', n: 2, req: [['Carp', 1], ['Wood', 1]], station: 'Campfire', lock: 'fishing' },
  { out: 'Pumpkin Porridge', n: 1, req: [['Pumpkin', 1], ['Rice Cake', 1]], station: 'Campfire', lock: 'season_autumn' },
];

const VILLAGERS = [
 {
  "id": "rosa",
  "name": "Grandma Boksun",
  "scene": "market",
  "x": -6.0,
  "y": 1.0,
  "ex": -6.7,
  "ey": 0.75,
  "place": "the bench in front of the mill",
  "es": null,
  "arrives": 0,
  "intro": "Oh my, a new face! Forgive me, dear... Since my husband passed, the mill has gone quiet and everything faded. Even my rice cakes taste gray.",
  "gray": [
   "The mill used to rumble from dawn. Now it's just me and the clock.",
   "I steam rice cakes out of habit, then don't eat them."
  ],
  "color": [
   "Come by anytime! The rice cakes are still warm.",
   "You look thin. Did you eat? Eat, eat!",
   "He would have liked you, you know."
  ],
  "season": [
   "Winter nights are long when you're alone. Come in, warm your hands.",
   "Spring! Time for mugwort rice cakes. Smell that?",
   "Too hot to light the steamer at noon. I work at dawn now.",
   "Autumn was his favorite. New rice, new rice cakes."
  ],
  "restored": "I can see the colors again... Thank you, dear. Truly.",
  "masil": [
   "Sit, sit. The night's long anyway. ...He used to sit right where you are.",
   "Look at the stars. In the city you can't see them, can you?",
   "Did you eat dinner? Don't lie to me."
  ],
  "chapters": [
   {
    "kind": "Pumasi",
    "invite": "Oh, perfect timing. I'm about to set rice cakes in the steamer, but these old arms aren't what they were. Would you lend me a hand?",
    "scene": [
     "Look at you, quick hands. Strange... someone doing what he used to do.",
     "Here, take some rice cakes. And I'll show you how I fry carrot pancakes.",
     "Pumasi gets paid back in work, you know. When your sauce jars need looking after, I'll come by."
    ],
    "hint": "By day, help steam rice cakes at the mill (the steamer by the door)",
    "spot": "steamer",
    "steps": [
     "You stoke the fire under the pot.",
     "You spread the rice flour in the steamer, layer by layer.",
     "Steam rises. You lift the lid together."
    ],
    "reward": [
     [
      "Rice Cake",
      3
     ]
    ],
    "unlock": "recipe_carrot_cake",
    "unlockText": "New recipe: Carrot Pancake",
    "favor": "favor_jang",
    "favorText": "Grandma Boksun will help look after your sauce jars (deeper taste)",
    "heart": 3.0
   },
   {
    "kind": "Saecham",
    "invite": "These days I can't bring myself to eat alone. If someone brought me a pot of doenjang stew, maybe...",
    "scene": [
     "You made this? With sauce you put down yourself? ...(She takes a spoonful and says nothing for a long while.)",
     "First time since he passed. Sitting across from someone, eating.",
     "It's good. Truly."
    ],
    "hint": "Bring her a doenjang stew for a work-break meal (saecham)",
    "need": "Doenjang Stew",
    "heart": 4.0
   },
   {
    "kind": "Masil",
    "invite": "Come by in the evening, if you like. I sit out on the bench in front of the mill.",
    "scene": [
     "He never said much. When he opened the mill before dawn, all he'd say was \"It's cold, sleep a bit more.\"",
     "I wanted to hear that so badly. Every morning.",
     "But since you started coming by... the evenings aren't so long."
    ],
    "hint": "In the evening, visit her on the bench in front of the mill (masil)",
    "reward": [
     [
      "Carrot Pancake",
      2
     ]
    ],
    "heart": 6.0
   },
   {
    "kind": "Saecham",
    "invite": "Spring greens season, and here I am with nothing on the table. He used to dig shepherd's purse on the back hill, and I'd season it...",
    "scene": [
     "(She picks up her chopsticks, puts them down, picks them up again.)",
     "This is it. A little bitter. That's what spring tastes like.",
     "Maybe I'll climb the back hill myself this year. Slowly."
    ],
    "hint": "Dig greens on the back hill, make Spring Greens, bring them as saecham",
    "need": "Spring Greens",
    "sn": 1,
    "heart": 3.0
   },
   {
    "kind": "Masil",
    "invite": "Come sit with me on the bench this evening. I've something to tell you about flowers.",
    "scene": [
     "Every Samjitnal he'd come down the hill with an armful of azaleas. He'd use a few petals for the pancakes and give me all the rest.",
     "\"Flowers aren't for eating, they're for looking at,\" he'd say. Silly man.",
     "I didn't look at a single flower last year. This year I did. Thanks to you."
    ],
    "hint": "In the evening, visit her on the bench in front of the mill (masil)",
    "reward": [
     [
      "Rice Flour",
      2
     ]
    ],
    "sn": 1,
    "heart": 5.0
   },
   {
    "kind": "Saecham",
    "invite": "Corn's in season, isn't it? Summers, he and I steamed a whole pot and called it dinner. A whole pot scares me now. I can't finish one alone.",
    "scene": [
     "He ate it row by row, neat as a typewriter. I just bit in anywhere. He teased me about it our whole lives.",
     "(She tries one row, very neatly, all the way to the end.)",
     "...No. I can't eat like this. Too fussy. (She laughs, and bites in anywhere.)"
    ],
    "hint": "Bring her Steamed Corn for a work-break meal (saecham)",
    "need": "Steamed Corn",
    "sn": 2,
    "heart": 3.0
   },
   {
    "kind": "Masil",
    "invite": "It's too hot to stay in the room at night. I'll be out on the bench. I put out a second fan.",
    "scene": [
     "To tell you the truth, I thought about putting the mill up for sale. How would I run those machines without him?",
     "But when it rains, everybody ducks in here and sits down. They're not even buying rice cakes.",
     "A village needs one place to come in out of the rain. ...I won't sell. Not this year, anyway."
    ],
    "hint": "In the evening, visit her on the bench in front of the mill (masil)",
    "reward": [
     [
      "Rice Cake",
      2
     ]
    ],
    "sn": 2,
    "heart": 5.0
   },
   {
    "kind": "Pumasi",
    "invite": "Been up to Sunset Hill? He and I planted that orchard, one tree a year from the year I married in. He built a bench up there too. Help me look for it, by day? I'll take the hill slowly.",
    "scene": [
     "He made it exactly wide enough for two. This side's me. That side's him.",
     "(She sits down on her side. After a while she pats the empty half with her palm.)",
     "Sit. He didn't build it to stay empty."
    ],
    "hint": "By day, find the old bench with her in the orchard on Sunset Hill",
    "spot": "orchard",
    "steps": [
     "You pull the vines away. There's a wooden bench under there.",
     "One leg's gone. She wedges it with a stone, first try.",
     "You trim the branch in front. The whole village comes into view."
    ],
    "reward": [
     [
      "Persimmon",
      2
     ]
    ],
    "unlock": "orchard_bench",
    "sn": 3,
    "heart": 4.0
   },
   {
    "kind": "Pumasi",
    "invite": "The new rice is in from the paddy. See that green machine? It pulls rice cake. It hasn't run once since he went. I'm going to try it today. You just stand next to me.",
    "scene": [
     "(The whole mill shakes. She has to shout over it.) He always cut the first piece and handed it to me! Never said a word! Never said it was hot, either! I burned my mouth EVERY TIME!",
     "(She cuts the first piece and holds it out to you.)",
     "It's hot. Blow on it first."
    ],
    "hint": "By day, run the rice-cake machine with her inside the mill",
    "spot": "millwheel",
    "steps": [
     "You pour in the soaked rice. She runs her hand once along the belt.",
     "The switch goes up. Clunk. Clunk. ...Clunkclunkclunkclunk.",
     "Steam, and then a long white rice cake that just keeps coming."
    ],
    "reward": [
     [
      "Rice Cake",
      4
     ]
    ],
    "unlock": "mill_running",
    "sn": 3,
    "from": 13,
    "heart": 6.0
   }
  ]
 },
 {
  "id": "theo",
  "name": "Mr. Dongsu",
  "scene": "market",
  "x": -1.4,
  "y": 1.0,
  "ex": 6.3,
  "ey": 1.35,
  "place": "the plastic chairs outside the corner store",
  "es": null,
  "arrives": 0,
  "intro": "Hmph. The forge behind the store's been cold for a year. Nothing worth making anymore.",
  "gray": [
   "Hmph.",
   "The hammer's heavier than it used to be."
  ],
  "color": [
   "Fire's roaring today. Feels good.",
   "Bring me good stone and I'll make you good tools.",
   "...Thanks. For before. Don't make it weird."
  ],
  "season": [
   "Cold hands, cold forge. Same every winter.",
   "Snow's off the roof. Guess I'll fix the gutters.",
   "Too hot at noon. I hammer at dawn now.",
   "Autumn's for sharp sickles. Fields need them before the frost."
  ],
  "restored": "Listen to that. The forge is singing again.",
  "masil": [
   "Sit. ...Want a sip? It's just sikhye. Don't look at me like that.",
   "Quiet night. I like it.",
   "The forge is banked for the night. It'll still be warm in the morning."
  ],
  "chapters": [
   {
    "kind": "Pumasi",
    "invite": "I'm thinking of lighting the forge again... but there's no one to work the bellows. You know how? Doesn't matter. You just pump.",
    "scene": [
     "...Good fire. First in a year.",
     "Pumasi's got to be paid back. Give me your hoe. ...There, sharpened. The ground won't feel so heavy now.",
     "And I'll show you how to make a copper watering can, while the fire's hot."
    ],
    "hint": "By day, work the bellows at the forge by the hardware store",
    "spot": "forge",
    "steps": [
     "You pump the bellows. The coals glow.",
     "Again. Sparks fly up.",
     "The fire roars. Mr. Dongsu picks up his hammer."
    ],
    "unlock": "recipe_copper_can",
    "unlockText": "New recipe: Copper Watering Can",
    "favor": "favor_hoe",
    "favorText": "Your hoe is sharpened: tilling takes less energy",
    "heart": 3.0
   },
   {
    "kind": "Masil",
    "invite": "...If you're not busy tonight, I sit outside the corner store. Not that I'm asking.",
    "scene": [
     "I've got a daughter. In Seoul. Does design, or something like that.",
     "We had a big fight. She asked what's the point of being a blacksmith these days. I said things too. Three years, no word.",
     "...You came from the city too. Is it a place where you hold on alone?"
    ],
    "hint": "In the evening, sit with him outside the corner store (masil)",
    "heart": 3.0
   },
   {
    "kind": "Letter",
    "invite": "I tried to write her a letter. These hands are good with iron, not with words. ...Would you write it for me?",
    "scene": [
     "...So I just post this. That's it?",
     "Thanks. Here, the first decent hoe I've made in a year. It's yours. Don't argue."
    ],
    "hint": "By day, help him write a letter to his daughter",
    "reward": [
     [
      "Fertile Hoe",
      1
     ]
    ],
    "heart": 6.0
   },
   {
    "kind": "Masil",
    "invite": "Drop by the forge tonight. I... got something in the post.",
    "scene": [
     "A reply. From her. I've carried it in my pocket for three days.",
     "(He hands it to you. It's one line long: \"Dad, me too.\")",
     "...One line. A whole year, and one line. And it's the best thing anyone's sent me."
    ],
    "hint": "In the evening, visit him in front of the store (masil)",
    "sn": 1,
    "heart": 4.0
   },
   {
    "kind": "Pumasi",
    "invite": "Rice-planting's coming and half the village's sickles are blunt. Work the bellows for me again?",
    "scene": [
     "Twelve sickles. Every house in the village. You know what they'll say? \"Dongsu's forge is going again.\"",
     "Here. Grocery money from the village. Half's yours."
    ],
    "hint": "By day, work the bellows at his forge (in front of the hardware store)",
    "spot": "forge",
    "steps": [
     "You pump the bellows. The coals go white.",
     "He hammers a sickle edge. Sparks.",
     "You dip it together. Steam hisses up."
    ],
    "sn": 1,
    "heart": 4.0,
    "gold": 120
   },
   {
    "kind": "Pumasi",
    "invite": "The reservoir's sluice is rusted shut. Water can't leave, so it sits, and it goes cloudy. Come down to the dam by day. One man can't turn that wheel.",
    "scene": [
     "Hear that? The water's moving again.",
     "Nothing wrong with the water. It just had no way out.",
     "...I'm talking about the sluice. Not people. The sluice."
    ],
    "hint": "By day, help him turn the sluice wheel on the reservoir dam",
    "spot": "sluice",
    "steps": [
     "You scrape off the rust and he works in the oil.",
     "You both hang off the wheel. It doesn't budge.",
     "Screeeech. Half a turn. Somewhere below, water starts to run."
    ],
    "sn": 2,
    "heart": 4.0
   },
   {
    "kind": "Masil",
    "invite": "...My daughter phoned. Come by tonight. Not because I need someone to talk to.",
    "scene": [
     "Three minutes. Two of them were about the weather.",
     "She said she's \"thinking of coming\" for Chuseok. Thinking of. Is that a yes or a no?",
     "...I'll clear out her room. Either way, it needed doing."
    ],
    "hint": "In the evening, sit with him outside the corner store (masil)",
    "sn": 2,
    "heart": 5.0
   },
   {
    "kind": "Saecham",
    "invite": "I was clearing out my daughter's room. Found a box. ...Let's look at it over some food. It's not a thing to open on an empty stomach.",
    "scene": [
     "(It's full of sketchbooks. The forge, page after page. Every flame has a little music note on it.)",
     "She was eight. I didn't know she drew these. I was busy hammering.",
     "\"What's design?\" I kept asking. ...This is. It started right here."
    ],
    "hint": "Bring him something to eat (any food)",
    "sn": 3,
    "heart": 4.0
   },
   {
    "kind": "Pumasi",
    "invite": "...She's here again. Says it's the weekend. Come work the bellows by day. It gets quiet with just the two of us.",
    "scene": [
     "(A long time later, she says it.) \"Dad. It still sings.\"",
     "...Mm. So it does.",
     "(That's all. They sit and watch the fire in exactly the same pose, right down to the hands on their knees.)",
     "(There's a new sign outside the store. She painted it. He has already wiped it three times.)"
    ],
    "hint": "By day, sit at the forge with Mr. Dongsu and his daughter",
    "spot": "forge",
    "steps": [
     "She gets to the bellows before you do. He pretends not to see.",
     "He lays the iron in. Nobody talks. All three of you look at the fire.",
     "Clang. Clang. Clang. Her foot keeps the time."
    ],
    "unlock": "forge_sign",
    "sn": 3,
    "from": 9,
    "guests": [
     "daughter"
    ],
    "heart": 6.0
   }
  ]
 },
 {
  "id": "mina",
  "name": "Mina",
  "scene": "farm",
  "x": 5.0,
  "y": -2.4,
  "ex": -2.35,
  "ey": -1.65,
  "place": "the bench in your yard",
  "es": null,
  "arrives": 0,
  "intro": "...Hi. Grandma says not to talk to strangers. Everything here is boring. Everything's gray.",
  "gray": [
   "The stream is boring. The fish are boring.",
   "Grandpa just sleeps all day now."
  ],
  "color": [
   "Did you catch anything big? Show me!",
   "Grandpa smiled today! A real smile!",
   "When I grow up I'm gonna have a farm like yours."
  ],
  "season": [
   "The stream froze! ...It's still boring though.",
   "Look, the frogs are back! Spring is the best!",
   "Summer means fishing every day! Grandpa says so!",
   "The leaves are crunchy! Listen! *crunch crunch*"
  ],
  "restored": "Everything looks so bright now! Is this what you see all the time?",
  "masil": [
   "Grandma's snoring already. Hehe.",
   "Do you think the fish sleep under the ice?",
   "When I grow up I'll live in the city. ...Or maybe not."
  ],
  "chapters": [
   {
    "kind": "Fish",
    "invite": "Grandpa's got an old fishing rod. Wanna fish together? Alone is boring. Stand close to the stream and press E. Catch one and show me!",
    "scene": [
     "Woah! You really caught one! Next time I'll catch a bigger one.",
     "Here, I found these seeds in Grandpa's shed. Plant them in spring!"
    ],
    "hint": "Catch a fish in the stream with Mina's rod",
    "reward": [
     [
      "Strawberry Seed",
      3
     ]
    ],
    "unlock": "fishing",
    "unlockText": "Fishing! New recipe: Grilled Fish",
    "heart": 2.0
   },
   {
    "kind": "Pumasi",
    "invite": "The stream froze! Grandpa made me a sled, but there's no one to push me... Push me? Please?",
    "scene": [
     "One more! ...No, you're tired, right? Hehe.",
     "To say thanks, I'll water your field in the mornings sometimes. Secretly."
    ],
    "hint": "Push Mina's sled on the frozen stream",
    "spot": "sled",
    "steps": [
     "You give the sled a push. Mina squeals.",
     "Faster! She digs in with her ice picks.",
     "One last long glide down the stream."
    ],
    "favor": "favor_water",
    "favorText": "Mina will sometimes water your crops in the morning",
    "heart": 3.0
   },
   {
    "kind": "Masil",
    "invite": "Grandma goes to sleep at nine. ...Can I come sit on your bench in the evening?",
    "scene": [
     "I snuck out. Grandma doesn't know.",
     "Mom and Dad work in the city. They said they'd come for New Year. They said that last year too.",
     "You came from the city too. Why is everyone there so busy?",
     "...Anyway. Now I've got somewhere to go in the evening."
    ],
    "hint": "In the evening, wait for Mina on the bench in your yard",
    "reward": [
     [
      "Sunflower Seed",
      5
     ]
    ],
    "unlock": "shop_sunflower",
    "unlockText": "Sunflower Seeds are now sold at the market",
    "heart": 6.0
   },
   {
    "kind": "Masil",
    "invite": "...Can I talk to you tonight? On the bench in your yard.",
    "scene": [
     "School starts again. New class. The kids from town call me \"the country girl.\"",
     "You're from the city. Were city kids nicer?",
     "...Not really? Huh. Okay. Then I'll just be the country girl who knows where the fish are."
    ],
    "hint": "In the evening, sit with Mina on the bench in your yard (masil)",
    "sn": 1,
    "heart": 4.0
   },
   {
    "kind": "Acorn",
    "invite": "Grandpa says there used to be a big oak on the back hill, where he played as a kid. It got cut down. Let's plant one! I saved acorns all winter.",
    "scene": [
     "(Mina pats the earth down with both hands, very seriously.)",
     "Grandpa will be so old by the time it's big. And I'll be... a grown-up. Weird.",
     "I'm going to tell him tonight. He'll pretend not to cry."
    ],
    "hint": "Plant an acorn with Mina in a clearing on the back hill",
    "reward": [
     [
      "Acorn",
      2
     ]
    ],
    "sn": 1,
    "heart": 5.0
   },
   {
    "kind": "Release",
    "invite": "Grandpa says you used to see the bottom of the reservoir! If lots of fish live there it gets clear again. Let's catch one and let it go together, okay?",
    "scene": [
     "Bye! Don't pretend you don't know me next time!",
     "(Mina squats at the edge and watches until the last ripple is gone.)",
     "Letting go is more fun than catching. Weird, right? Don't tell Grandpa."
    ],
    "hint": "Catch a fish, then by day let it go with Mina at the stone steps on the reservoir's west side",
    "sn": 2,
    "heart": 4.0
   },
   {
    "kind": "Masil",
    "invite": "Mom and Dad came. And went. ...I'll be on your bench tonight.",
    "scene": [
     "It was their summer holiday. They stayed two nights. Mom measured how tall I am and marked it on the door.",
     "I waved until I couldn't see the car. I didn't cry.",
     "...I cried a little. But I've got someone I can tell now, so it's fine."
    ],
    "hint": "In the evening, sit with Mina on the bench in your yard (masil)",
    "sn": 2,
    "heart": 5.0
   },
   {
    "kind": "Pumasi",
    "invite": "My acorn sprouted! I planted another one in spring, all by myself. It was a secret! But it's getting cold. We have to give it a blanket! It's by the big tree on the back hill!",
    "scene": [
     "Will it be okay by itself all winter? ...It says yes. It says the roots don't take a break.",
     "Mom said something like that. \"Even when you can't see us, we're busy loving you down there.\" I thought she was being weird.",
     "...I get it now. A little."
    ],
    "hint": "By day, tuck in Mina's oak sprout by the big tree on the back hill",
    "spot": "sprout",
    "steps": [
     "You gather leaves by the armful. Mina only takes the prettiest ones.",
     "You heap them round the sprout, soft and deep. The two leaves stay out.",
     "Mina puts her ear to the ground. \"It's asleep.\""
    ],
    "reward": [
     [
      "Acorn",
      1
     ]
    ],
    "unlock": "mina_sprout",
    "sn": 3,
    "heart": 3.0
   },
   {
    "kind": "Pumasi",
    "invite": "Mom and Dad came AGAIN! And it's not even a holiday! ...But they're going on the bus today. Will you be at the stop with me?",
    "scene": [
     "(The bus goes round the bend. This time Mina doesn't hold it in. She cries out loud, for a good long while.)",
     "...Okay. Done. Last time I pretended I didn't cry. That was way harder.",
     "They're coming next month too! I drew a circle on the calendar. Then Mom drew one. Then Dad did!"
    ],
    "hint": "By day, see Mina's parents off with her at the bus stop",
    "spot": "sendoff",
    "steps": [
     "You take a bag. It's heavier than when they came, full of persimmons and rice cake.",
     "Mina ties her mom's scarf again. A little crooked.",
     "The bus pulls in. Mina waves. Then she runs back for one more hug."
    ],
    "sn": 3,
    "from": 9,
    "guests": [
     "minamom",
     "minadad"
    ],
    "heart": 6.0
   }
  ]
 },
 {
  "id": "mayor",
  "name": "Village Head Park",
  "scene": "market",
  "x": -3.9,
  "y": 0.9,
  "ex": 5.55,
  "ey": -3.05,
  "place": "the bench outside the village hall",
  "es": null,
  "arrives": 0,
  "intro": "Well now, you must be the one who moved into the empty house! I'm Park, the village head. Not many young folks left around here... it's good to see a new face. I make the announcements every morning on that loudspeaker.",
  "gray": [
   "Eating well? You look thin. City folks always do.",
   "If you hear the loudspeaker crackle, that's me. Don't laugh at my voice."
  ],
  "color": [
   "This village used to be full of children. Now it's quiet... but you're here now.",
   "Need a hand with anything? One announcement and the whole village comes running."
  ],
  "season": [
   "Winter's when we make meju for the sauces. Grandma Boksun knows how.",
   "Spring! Time to open the sauce jars and let the sun in.",
   "Hot, isn't it? Come sit in the pavilion when it gets too much.",
   "Autumn's busy. Kimchi-making day is coming, everyone will need a hand."
  ],
  "restored": "Ha! Look at that, the village has color in it again.",
  "masil": [
   "The hall's warm tonight, thanks to you. The old folks are playing hwatu inside.",
   "Count the lit windows with me. ...One more than last year."
  ],
  "chapters": [
   {
    "kind": "Pumasi",
    "invite": "The old folks at the village hall need coal briquettes in for the winter, but my back, I tell you...",
    "scene": [
     "Ah, that's a relief. Young hands are something else.",
     "Pumasi gets paid back. When you need hands, one announcement and the whole village will come."
    ],
    "hint": "By day, carry coal briquettes into the village hall",
    "spot": "briquettes",
    "steps": [
     "You carry a stack of briquettes inside. Your hands go black.",
     "Another stack. An old man inside says thank you.",
     "The last one. The hall's stove is lit."
    ],
    "favor": "favor_hands",
    "favorText": "The village head will call the neighbors when you need a hand",
    "heart": 3.0
   },
   {
    "kind": "Saecham",
    "invite": "After the broadcast my throat's all scratchy. Came out without breakfast again...",
    "scene": [
     "Well I'll be. When did someone last bring me food?",
     "Being village head, everyone asks me to do something for them. Nobody asks if I've eaten."
    ],
    "hint": "Bring the village head something to eat (any food)",
    "heart": 3.0
   },
   {
    "kind": "Masil",
    "invite": "I sit out by the village hall of an evening. Come keep an old man company.",
    "scene": [
     "Fifteen years I've been village head. In that time, twelve houses went empty.",
     "The school closed too. Some nights I can't sleep, wondering if the village will just... disappear.",
     "But you came. A light came on in an empty house... you don't know how good that felt."
    ],
    "hint": "In the evening, visit him outside the village hall (masil)",
    "heart": 6.0
   },
   {
    "kind": "Saecham",
    "invite": "Rice planting's coming and I'm counting hands. Twelve houses empty... I can't even eat for worrying.",
    "scene": [
     "You're a stubborn one, feeding me again. ...It does help.",
     "You'll come to the planting? Good. With you that's one more pair of hands than last year."
    ],
    "hint": "Bring the village head something to eat (any food)",
    "sn": 1,
    "heart": 3.0
   },
   {
    "kind": "Masil",
    "invite": "Sit with me by the hall stove tonight. I'm practicing tomorrow's announcement.",
    "scene": [
     "\"Attention, residents...\" Ha. Fifteen years and I still rehearse.",
     "The year the school closed I almost quit. Who was I making announcements for?",
     "Now I know: for whoever's listening. Even one person. Even you."
    ],
    "hint": "In the evening, visit him by the village hall stove (masil)",
    "sn": 1,
    "heart": 5.0
   },
   {
    "kind": "Pumasi",
    "invite": "The weeds on the old school road are up to my waist. Nobody goes there, but I can't stand to watch a road disappear. Lend me a sickle arm?",
    "scene": [
     "Well, look at that. Hopscotch. Who drew this... My youngest was the last one to graduate, you know.",
     "A road disappears when nobody walks it. So come and walk it sometimes. Even with no errand."
    ],
    "hint": "By day, help him cut the weeds on the old school road (east end of the village)",
    "spot": "weeds",
    "steps": [
     "You cut into the weeds. Grasshoppers go everywhere.",
     "He gathers what you cut into neat bundles.",
     "The road comes out from under the grass, chalk lines and all."
    ],
    "unlock": "school_path",
    "sn": 2,
    "heart": 3.0
   },
   {
    "kind": "Masil",
    "invite": "Found something in the hall's storeroom. Come by this evening and I'll show you.",
    "scene": [
     "The school bell. I took it down the day they closed. Couldn't let the scrap man have it.",
     "Ever seen a graduation with one graduate? The whole village came. We clapped so hard the boy cried.",
     "(He rings it, very softly. Every head in the hall turns.)"
    ],
    "hint": "In the evening, visit him inside the village hall (masil)",
    "sn": 2,
    "heart": 5.0
   },
   {
    "kind": "Saecham",
    "invite": "That bell, now. I've been walking round the hall thinking where to hang it, and I've gone and missed my meal. The school's closed, and the hall's too small.",
    "scene": [
     "Here I was thinking about where to hang it. I never once thought about who'd hear it.",
     "When that bell rang, folks in the paddies used to straighten their backs. It was the children's bell, but the grown-ups waited for it more.",
     "That's it. Out by the fields, where everybody can hear."
    ],
    "hint": "Bring him something to eat (any food)",
    "sn": 3,
    "heart": 3.0
   },
   {
    "kind": "Pumasi",
    "invite": "I've put up posts by the turn to the old school. Hanging the bell, though, that I can't do alone. Come and hold it for me by day.",
    "scene": [
     "Go on, ring it. You first. ...Harder. It won't break.",
     "(Daeng... daeng... It carries to the far end of the fields. One by one, people straighten up and look this way. Somebody waves.)",
     "The day we took it down, I thought it was the bell for \"it's over\". It wasn't. It was the bell for \"take a rest\"."
    ],
    "hint": "By day, help him hang the school bell (east end of the village)",
    "spot": "schoolbell",
    "steps": [
     "You lift it together. It's much heavier than it looks.",
     "He hooks it on, ties the rope, and tugs it twice to be sure.",
     "You rub off the dust. There are small letters: \"Branch School, 1958\"."
    ],
    "unlock": "bell_up",
    "sn": 3,
    "heart": 6.0
   }
  ]
 },
 {
  "id": "myeong",
  "name": "Mrs. Myeongsuk",
  "scene": "market",
  "x": 7.5,
  "y": 3.0,
  "ex": 8.7,
  "ey": 1.15,
  "place": "the plastic chairs in front of Happy Mart",
  "es": null,
  "arrives": 0,
  "intro": "Welcome! ...Oh, you're the one in the empty house. I'm Myeongsuk, I run Happy Mart. Need anything, I've probably got it. Except company.",
  "gray": [
   "Same shelves, same faces. Well. Fewer faces.",
   "My son's in Seoul. University. He's busy."
  ],
  "color": [
   "Ice cream's half price for you. Don't tell the village head.",
   "He called yesterday! Talked for twenty minutes. Twenty!"
  ],
  "season": [
   "Briquettes and instant noodles, that's winter in this village.",
   "Seedlings are in! Peppers this year? Plant them by May.",
   "Watermelons in the cooler. The kids come for the ice cream.",
   "Kimchi season. Salt's selling like crazy."
  ],
  "restored": "Ha. The shelves look brighter. Or maybe it's me.",
  "masil": [
   "Sit, sit. The store can watch itself for an hour.",
   "The street light hums. I like that sound."
  ],
  "chapters": [
   {
    "kind": "Saecham",
    "invite": "I sell barley tea all day and never drink any. The bottled stuff... it's not the same as boiled at home.",
    "scene": [
     "Oh. It's still a little warm. You brought it in this old glass bottle and everything.",
     "My mother kept barley tea in a bottle exactly like this. In the fridge door."
    ],
    "hint": "Boil barley tea at your agungi and bring her a bottle",
    "need": "Homemade Barley Tea",
    "sn": 1,
    "heart": 3.0
   },
   {
    "kind": "Masil",
    "invite": "Come sit out front tonight, if you're not busy. I close up at eight.",
    "scene": [
     "I called my son today. He didn't pick up. He's busy, of course.",
     "You know what? I'm busy too. I just pretend I'm not, so he doesn't feel bad.",
     "...I'll text him instead. \"Eat well.\" That's what moms say when they mean everything else."
    ],
    "hint": "In the evening, sit with her on the plastic chairs in front of Happy Mart (masil)",
    "reward": [
     [
      "Barley Tea",
      3
     ]
    ],
    "sn": 1,
    "heart": 5.0
   },
   {
    "kind": "Pumasi",
    "invite": "See that freezer outside the stationery shop? Its owner asked me to look after it when she went to the hospital. That was two years ago. Help me clean it? Let's see if it runs.",
    "scene": [
     "It runs! Kids used to come running from everywhere when they heard that sound.",
     "I'll fill it with ice pops. So what if Mina's the only kid? One is still \"the kids\".",
     "...I should call her at the hospital. Tell her it's humming."
    ],
    "hint": "By day, help her clean the old freezer outside the stationery shop",
    "spot": "freezer",
    "steps": [
     "You wipe off the dust. The rag goes black.",
     "You plug it in. ...Nothing.",
     "Mrs. Myeongsuk gives its side a slap. Hmmmmm."
    ],
    "unlock": "freezer_on",
    "sn": 2,
    "heart": 4.0
   },
   {
    "kind": "Masil",
    "invite": "I'm closing at eight sharp tonight. Come sit out front and fan yourself with me.",
    "scene": [
     "Twenty-three years without a summer holiday. In case a customer came. Three a day, they come.",
     "The sea's two hours by bus. Two hours!",
     "One day before autumn I'm putting up a sign: \"Closed today.\" ...I already bought the paper."
    ],
    "hint": "In the evening, sit with her on the plastic chairs in front of Happy Mart (masil)",
    "reward": [
     [
      "Barley Tea",
      2
     ]
    ],
    "sn": 2,
    "heart": 5.0
   },
   {
    "kind": "Pumasi",
    "invite": "I bought that paper in summer, and look, summer's gone. Today I'm really writing it. Come out front and watch my lettering. My hand's shaking, would you believe it.",
    "scene": [
     "There. The first morning nobody needs me, I put this up and get on the first bus.",
     "I'm picking up the stationery lady at the hospital on the way. They're letting her out for the day. I played her the freezer over the phone, you know. She cried.",
     "If you need anything, buy it before then. That day I'm a customer too."
    ],
    "hint": "By day, help her write the \"Closed today\" sign in front of Happy Mart",
    "spot": "closed",
    "steps": [
     "\"Closed to\"... and the brush stops. \"...But three people do come.\"",
     "She writes the rest. The letters get bigger as they go.",
     "You hold it against the wall and both step back. Crooked. You can read it from the bus stop."
    ],
    "unlock": "closed_sign",
    "sn": 3,
    "heart": 3.0
   },
   {
    "kind": "Masil",
    "invite": "I went. To the sea. Come by this evening, I've got something to show you.",
    "scene": [
     "(She pours a handful of shells onto the bench. A good deal of sand comes too.)",
     "We sat and did nothing, the two of us. Two whole hours. The waves just keep coming. They work harder than I do.",
     "And when I got back? The village head says the whole village was bored all day. ...So I'm someone people notice when she's gone. How about that."
    ],
    "hint": "In the evening, sit with her on the plastic chairs in front of Happy Mart (masil)",
    "sn": 3,
    "heart": 6.0
   }
  ]
 },
 {
  "id": "hangyeol",
  "name": "Hangyeol",
  "scene": "market",
  "x": 3.05,
  "y": -6.35,
  "ex": 262.15,
  "ey": 6.6,
  "place": "the bench by the reservoir",
  "es": "lake",
  "arrives": 2,
  "intro": "Hello! I'm Hangyeol, the new mail carrier. Started today. I've been lost three times already.",
  "gray": [
   "Mostly bills. And seed catalogs. Nobody writes letters.",
   "It's fine. I'm used to it. ...Being lost, I mean."
  ],
  "color": [
   "Somebody wrote an actual letter today! By hand! I drove extra slow.",
   "Grandma Boksun waves from the mill now. Every morning."
  ],
  "season": [
   "In winter the letters arrive cold. I warm them in my jacket first.",
   "Seed parcels, all day long. The whole bag rattles.",
   "I wrap everything in plastic when it rains. The mail stays dry. I don't.",
   "Chuseok parcels! I can't see over the back of the bike."
  ],
  "restored": "My bag feels light today. ...I checked twice. I delivered everything.",
  "masil": [
   "(The light on the water goes out bit by bit. Neither of you is in a hurry.)",
   "The bike makes a ticking sound when it cools. Listen. ...There."
  ],
  "chapters": [
   {
    "kind": "Pumasi",
    "invite": "These addresses! \"The persimmon-tree house.\" \"The old man's mill.\" None of it's on my map. Could you... look at them with me?",
    "scene": [
     "\"The empty house on the lower lane\"... that's you? I'm so sorry. It isn't empty anymore, is it.",
     "I'll write it properly on my list. What should I put? ...Just your name? I like that. A name."
    ],
    "hint": "By day, help sort the mail at the red motorbike by the bus stop",
    "spot": "postbike",
    "steps": [
     "\"The persimmon-tree house.\" Nobody lives there now. You set it aside.",
     "\"The old man's mill.\" That's Grandma Boksun's.",
     "\"The empty house on the lower lane.\" ...That's your house."
    ],
    "sn": 2,
    "heart": 3.0
   },
   {
    "kind": "Saecham",
    "invite": "Lunch? Oh, I ate. On the bike. A triangle kimbap. ...I got used to eating standing up.",
    "scene": [
     "Food has a taste when you sit down for it. Who knew.",
     "I failed the same exam four times, in Seoul. The fourth time I packed before the results came out.",
     "Here it's twenty letters a day. I like twenty. Twenty ends."
    ],
    "hint": "Bring Hangyeol something to eat (any food)",
    "sn": 2,
    "heart": 4.0
   },
   {
    "kind": "Masil",
    "invite": "After work I park by the reservoir and look at the water. The bench under the willow. If you're bored... come by.",
    "scene": [
     "(An envelope comes out of the bag. The returned letter from the persimmon-tree house.)",
     "\"Addressee unknown.\" Stamped three times. A mother to her son. And now the sender's gone too.",
     "The rules say I should destroy it. I can't. If somebody visits that house, at Chuseok maybe, I'll hand it over.",
     "I'll keep it until then. Not losing things is... the one thing I'm good at."
    ],
    "hint": "In the evening, sit with Hangyeol on the bench by the reservoir (masil)",
    "unlock": "letter_kept",
    "sn": 2,
    "heart": 6.0
   },
   {
    "kind": "Pumasi",
    "invite": "I'm making a new notebook. All the addresses that aren't on the map. I know them now, so the next person won't get lost. Would you look it over with me?",
    "scene": [
     "There's one letter left in the bag. It's... mine. From Seoul. It's been at the very bottom since spring.",
     "I looked after everyone else's letters so carefully. And I couldn't open my own.",
     "...A little longer. Not much longer."
    ],
    "hint": "By day, go over the new address book at the red motorbike by the bus stop",
    "spot": "postbike",
    "steps": [
     "\"The old man's mill.\" Next to it: \"Boksun. Waves every morning.\"",
     "\"The persimmon-tree house.\" Not crossed out. \"Key with the village head.\"",
     "The lower lane. There's a name there. Yours, just as you wrote it in summer."
    ],
    "sn": 3,
    "from": 8,
    "heart": 4.0
   },
   {
    "kind": "Masil",
    "invite": "Could you come to the bench this evening? I don't think I can open it by myself.",
    "scene": [
     "(Hangyeol opens the envelope. The result of the fourth exam. A long look, and then, of all things, a laugh.)",
     "Failed. By two questions. ...I carried this around for half a year. It's one sheet of paper.",
     "I'm not taking it again. And I'm not running away this time. I can tell the difference now. I just like it here. ...It feels good to say that out loud.",
     "(The paper gets folded, and goes into the back of the notebook. Not the bag. The notebook.)"
    ],
    "hint": "In the evening, sit with Hangyeol on the bench by the reservoir (masil)",
    "sn": 3,
    "heart": 6.0
   }
  ]
 }
];  // generated from VillagerDB.cs by vgen.py

const SPIRIT_FOOD = {
  'Sunshine Shard': [3, 0, 0, 0], Sunflower: [2, 0, 0, 0], Corn: [1, 0, 0, 0], "Earth's Breath": [0, 3, 0, 0],
  Carrot: [0, 1, 0, 0], Potato: [0, 1, 0, 0], Pumpkin: [0, 2, 0, 0], Minnow: [0, 0, 1, 0], Carp: [0, 0, 2, 0],
  'Golden Koi': [0, 0, 5, 0], 'Grilled Fish': [0, 0, 2, 0], Apple: [0, 0, 0, 1], Strawberry: [0, 0, 0, 1],
  'Strawberry Jam': [0, 0, 0, 3], 'Carrot Pancake': [0, 1, 0, 2], 'Pumpkin Porridge': [0, 1, 0, 2], 'Star Fragment': [1, 1, 1, 1],
  'Wild Garlic': [0, 0, 0, 1], 'Fern Sprout': [0, 1, 0, 0], Morel: [0, 2, 0, 0], 'Spring Greens': [0, 1, 0, 1], 'Morel Soup': [0, 2, 1, 0],
  Bluegill: [0, 0, 2, 0], Moonfin: [0, 0, 3, 0], Glassfish: [0, 0, 4, 0], 'Wild Raspberry': [0, 0, 0, 1], Watercress: [0, 0, 1, 0],
  Pear: [0, 0, 1, 1], Persimmon: [1, 0, 0, 1], 'Dried Persimmon': [2, 1, 0, 2],
};
const COLORS = ['sun', 'earth', 'water', 'bloom'];
const FORM_NAMES = { spirit_gray: 'Gray Dokkaebi Fire', spirit_prism: 'Rainbow Dokkaebi Fire', spirit_sun_young: 'Little Amber Flame', spirit_sun_grown: 'Amber Dokkaebi Fire', spirit_earth_young: 'Little Green Flame', spirit_earth_grown: 'Green Dokkaebi Fire', spirit_water_young: 'Little Blue Flame', spirit_water_grown: 'Blue Dokkaebi Fire', spirit_bloom_young: 'Little Pink Flame', spirit_bloom_grown: 'Pink Dokkaebi Fire' };

const PHOTOS = [
  [0, 'w1', 'First Light', 'Harvest your first Carrot.', 'harvest', 'Carrot', 'Items/carrot'],
  [0, 'w2', 'A Warm Bowl', 'Eat something you cooked.', 'eat_cooked', null, 'Items/roasted_carrot'],
  [0, 'w3', 'Early Night', 'Go to bed before midnight.', 'sleep_early', null, 'World/bed'],
  [0, 'w4', 'A Gray Friend', 'Meet a little spirit.', 'spirit_found', null, 'Spirit/spirit_gray'],
  [0, 'w5', 'Cold Water', 'Drink at the well.', 'drink', null, 'World/well_winter'],
  [0, 'w6', 'Hello, Neighbor', 'Talk to a villager.', 'villager_met', null, 'Villagers/rosa_0'],
  [1, 's1', 'Strawberry Season', 'Harvest a Strawberry.', 'harvest', 'Strawberry', 'Items/strawberry'],
  [1, 's2', 'A Little Color', "Grant a villager's wish.", 'wish', null, 'Villagers/mina_1'],
  [1, 's3', 'Rainy Day', 'Wake up to spring rain.', 'rain_morning', null, 'Tiles/tilled_wet'],
  [1, 's4', 'First Catch', 'Catch a fish.', 'fish', null, 'Items/minnow'],
  [1, 's5', 'Sharing', 'Share food with the village.', 'share', null, 'World/donation_box'],
  [1, 's6', 'Growing Up', 'Your spirit grows up a little.', 'spirit_young', null, 'Spirit/spirit_bloom_young'],
  [2, 'u_mail', 'The Red Motorbike', 'Say hello to the new mail carrier.', 'villager_met', 'hangyeol', 'Photos/u_mail'],   // F-2c: people and days instead of things
  [2, 'u_dano', 'Sweet-Flag Water', 'Wash your hair under the zelkova on Dano.', 'rite', 'dano', 'Photos/u_dano'],
  [2, 'u_pancake', 'Pancakes in the Rain', 'Eat pancakes at the mill during the monsoon.', 'rite', 'pancake', 'Photos/u_pancake'],
  [2, 'u_rice', 'Standing Again', 'Stand the fallen rice up after the rain.', 'rite', 'rice_up', 'Photos/u_rice'],
  [2, 'u_bongsunga', 'Ten Red Fingernails', 'Dye your nails with balsam in your own yard.', 'rite', 'bongsunga', 'Photos/u_bongsunga'],
  [2, 'u_boknal', 'Feet in the Creek', 'Rest by the creek on Boknal.', 'rite', 'boknal', 'Photos/u_boknal'],
  [3, 'a_grave', 'The Grass on the Hill', 'Cut the grass on the back hill with the neighbors.', 'rite', 'grave', 'Photos/a_grave'],   // F-3c
  [3, 'a_moon', 'A Full Bench', 'Watch the Chuseok moon under the zelkova.', 'rite', 'moon', 'Photos/a_moon'],
  [3, 'a_shower', 'Before the Rain', 'Bring in the village chilies before the shower.', 'rite', 'shower', 'Photos/a_shower'],
  [3, 'a_rice', 'What We Planted', 'Cut the rice in the big paddy.', 'rite', 'rice_cut', 'Photos/a_rice'],
  [3, 'a_tteok', 'Never an Empty Plate', 'Take new-rice tteok to a neighbor.', 'rite', 'tteok', 'Photos/a_tteok'],
  [3, 'a_gimjang', 'Red Gloves', 'Make kimjang kimchi in your own yard.', 'rite', 'gimjang', 'Photos/a_gimjang'],
  [4, 'y_snow', 'Facing the Bus Stop', 'Go out to Mina on the day of the first snow.', 'rite', 'snow2', 'Photos/y_snow'],   // F-4b: one more year
  [4, 'y_dongji', 'One More Bowl', 'Serve the solstice porridge in your own yard.', 'rite', 'dongji2', 'Photos/y_dongji'],
  [4, 'y_moon', 'You Say When', 'Light the moon house in the second winter.', 'rite', 'moon2', 'Photos/y_moon'],
].map(p => ({ season: p[0], id: p[1], title: p[2], hint: p[3], evt: p[4], arg: p[5], sprite: p[6] }));
const photoTotal = () => PHOTOS.filter(p => p.season < 4 && S().photos.includes(p.id)).length;   // old saves may still hold photos that were replaced

// ------------------------------------------------------------------ scenes
// the expanded farm (Assets/Resources/Maps/farm.json, inlined by build.py): one glyph per tile, 1 tile = 1 unit = 32 px
const MAP = /*__MAP__*/null;
const boundsOf = m => ({ x0: m.originX, y0: m.originY - m.height, x1: m.originX + m.width, y1: m.originY });
const MAPB = boundsOf(MAP);
// the forest (Assets/Resources/Maps/forest.json): opens in spring; a gray forest you bring back to colour
const FOREST = /*__FOREST__*/null;
const FORB = boundsOf(FOREST);
const forestAt = (cx, cy) => { const c = cx - FOREST.originX, r = FOREST.originY - 1 - cy; return r >= 0 && r < FOREST.height && c >= 0 && c < FOREST.width ? FOREST.rows[r][c] : '#'; };
const FCELLS = [];
FOREST.rows.forEach((row, r) => [...row].forEach((ch, c) => FCELLS.push([FOREST.originX + c, FOREST.originY - 1 - r, ch])));
const FSPOTS = FCELLS.filter(([, , ch]) => ch === 'c');                 // north, west, south (map order)
const FSEAT = FCELLS.filter(([, , ch]) => ch === 's').map(([x, y]) => [x + 0.5, y + 0.5])[0];
const FTREE = (() => { const o = FCELLS.filter(([, , ch]) => ch === 'O'); const xs = o.map(c => c[0]), ys = o.map(c => c[1]); return [(Math.min(...xs) + Math.max(...xs) + 1) / 2, Math.min(...ys)]; })();
const FORAGE_SPOTS = FCELLS.filter(([, , ch]) => ch === 'f').map(([x, y]) => [x, y]);
const CLEARING_NAMES = ['north', 'west', 'south'];
// the lake (Assets/Resources/Maps/lake.json): opens in summer; release fish to clear it, zone by zone
const LAKE = /*__LAKE__*/null;
const LAKB = boundsOf(LAKE);
const lakeAt = (cx, cy) => { const c = cx - LAKE.originX, r = LAKE.originY - 1 - cy; return r >= 0 && r < LAKE.height && c >= 0 && c < LAKE.width ? LAKE.rows[r][c] : '#'; };
const LCELLS = [];
LAKE.rows.forEach((row, r) => [...row].forEach((ch, c) => LCELLS.push([LAKE.originX + c, LAKE.originY - 1 - r, ch])));
const LMID = ch => LCELLS.filter(([, , c]) => c === ch).map(([x, y]) => [x + 0.5, y + 0.5]);
const LSTEPS = LMID('X')[0], LBENCH = LMID('h')[0], LFISH = LMID('F');
const LFORAGE_SPOTS = LCELLS.filter(([, , ch]) => ch === 'f').map(([x, y]) => [x, y]);
const LAKE_THRESH = [10, 25, 45], LAKE_ZONES = ['west cove', 'middle of the lake', 'east cove'];
const FISH_POINTS = { Minnow: 1, Carp: 2, Bluegill: 2, Moonfin: 3, Glassfish: 4, 'Golden Koi': 5 };
const RELEASABLE = ['Minnow', 'Carp', 'Bluegill', 'Moonfin', 'Glassfish'];   // the Golden Koi stays with you
const lakeBlocked = (cx, cy) => '#~RWB'.includes(lakeAt(cx, cy));
// Sunset Hill (Assets/Resources/Maps/hill.json): opens in autumn; old fruit trees, a drying rack, the overlook
const HILL = /*__HILL__*/null;
// village map (M): same rules as VillageMap.cs, positions from Assets/Resources/Maps/villagemap.json
const VMAP = /*__VMAP__*/null;
// H-2: the mill, the corner store and the village hall (rooms.json, drawn by rooms.py). They sit inside the
// market scene, east of the market; the room the player stands in decides the camera (InteriorRooms.cs).
const ROOMS = (/*__ROOMS__*/null || { rooms: [] }).rooms;
const roomW = (r, px, py) => [r.originX + (px - r.w / 2) / 32, r.originY + (r.h / 2 - py) / 32];
const roomRect = r => ({ x0: r.originX - r.w / 64, x1: r.originX + r.w / 64, y0: r.originY - r.h / 64, y1: r.originY + r.h / 64 });
const roomAt = (x, y) => G && G.scene === 'market' ? ROOMS.find(r => { const b = roomRect(r); return x >= b.x0 && x <= b.x1 && y >= b.y0 && y <= b.y1; }) : null;
const roomAnchor = (id, name, fb) => { const r = ROOMS.find(r => r.id === id), a = r && r.anchors.find(a => a.name === name); return a ? roomW(r, a.x, a.y) : fb; };
const STORE_KEEPER = roomAnchor('store', 'keeper', [3.92, 3.01]);
const VMAP_IDS = ['farm', 'market', 'forest', 'hill', 'lake', 'starhill'];
const VMAP_NAME = { farm: 'Home', market: 'Market', forest: 'Back Hill', hill: 'Sunset Hill', lake: 'Reservoir', starhill: 'Star Hill' };
const HILB = boundsOf(HILL);
const hillAt = (cx, cy) => { const c = cx - HILL.originX, r = HILL.originY - 1 - cy; return r >= 0 && r < HILL.height && c >= 0 && c < HILL.width ? HILL.rows[r][c] : '#'; };
const HCELLS = [];
HILL.rows.forEach((row, r) => [...row].forEach((ch, c) => HCELLS.push([HILL.originX + c, HILL.originY - 1 - r, ch])));
const HTREES = HCELLS.filter(([, , ch]) => 'APK'.includes(ch)).slice(0, 6);            // [x, y, kind] in map order
const HRACK = HCELLS.filter(([, , ch]) => ch === 'D').map(([x, y]) => [x + 0.5, y + 0.5])[0];
const HBENCH = (() => { const v = HCELLS.filter(([, , ch]) => ch === 'V'); return [(Math.min(...v.map(c => c[0])) + Math.max(...v.map(c => c[0])) + 1) / 2, v[0][1] + 0.5]; })();
const hillBlocked = (cx, cy) => '#CAPKDRBG'.includes(hillAt(cx, cy));
const FRUIT = { A: 'Apple', P: 'Pear', K: 'Persimmon' }, KIND = { A: 'apple', P: 'pear', K: 'persimmon' };
const forestBlocked = (cx, cy) => { const ch = forestAt(cx, cy); return '#~wOB'.includes(ch) || (ch === 'L' && !debrisCleared(cx, cy)); };
const mapAt = (cx, cy) => { const c = cx - MAP.originX, r = MAP.originY - 1 - cy; return r >= 0 && r < MAP.height && c >= 0 && c < MAP.width ? MAP.rows[r][c] : ' '; };
const MAPCELLS = [];  // [cellX, cellY, glyph]
MAP.rows.forEach((row, r) => [...row].forEach((ch, c) => MAPCELLS.push([MAP.originX + c, MAP.originY - 1 - r, ch])));
const isDebris = ch => ch === 'g' || ch === 'k' || ch === 'o';
const DEBRIS_TOTAL = MAPCELLS.filter(([, , ch]) => isDebris(ch)).length;
const exitRect = e => [Math.min(e.x0, e.x1), Math.min(e.y0, e.y1), Math.max(e.x0, e.x1), Math.max(e.y0, e.y1)];
const inRect = ([x0, y0, x1, y1], x, y, pad = 0) => x >= x0 - pad && x <= x1 + pad && y >= y0 - pad && y <= y1 + pad;
const arrival = from => { const a = MAP.arrivals.find(a => a.from === from); return a ? [a.x, a.y] : [0, 0]; };
const SCENES = {
  // the farm is bigger than the screen: the camera (cx, cy) follows the player inside the map
  farm: { ww: CW / 64, wh: CH / 64, cx: 0, cy: 0, bg: () => 'World/bg_farmmap_' + seasonKey(), outdoor: true, map: true, bounds: () => MAPB },
  forest: { ww: CW / 64, wh: CH / 64, cx: 0, cy: 0, bg: () => 'World/bg_forest_gray_' + seasonKey(), outdoor: true, map: true, bounds: () => FORB },
  lake: { ww: CW / 64, wh: CH / 64, cx: 0, cy: 0, bg: () => 'World/bg_lake_gray_' + seasonKey(), outdoor: true, map: true, bounds: () => LAKB },
  sunset: { ww: CW / 64, wh: CH / 64, cx: 0, cy: 0, bg: () => 'World/bg_hill_gray_' + seasonKey(), outdoor: true, map: true, bounds: () => HILB },
  home: { ww: 9, wh: 5.0625, cx: 0, cy: 0, bg: () => unlocked('ending_seen') ? 'World/bg_home' : 'World/bg_home_gray' },   // ending A: gray until the end
  // V-1: the village is two screens wide and one and a half tall (market.json); the old lane keeps every coordinate
  market: { ww: CW / 64, wh: CH / 64, cx: 0, cy: 0, bg: () => 'World/bg_village_' + seasonKey(), outdoor: true, map: true, bounds: () => VILB },
  haggle: { ww: 17.95, wh: 10.04, cx: -0.035, cy: -0.079, bg: () => 'World/bg_minigame' },
  hill: { ww: 17.92, wh: 10.24, cx: 0, cy: 0, bg: () => 'World/bg_starhill' },
};
// V-1: the bigger village (Assets/Resources/Maps/market.json, VillageGrid / VillageRumor.cs, VillageSpots.cs)
const VILLAGE = /*__VILLAGE__*/null;
const VILB = { x0: -9.05, y0: -10.96, x1: 27.95, y1: 5.04 }, VCENTER = [9.45, -2.96];
const vAt = (cx, cy) => { const c = cx - VILLAGE.originX, r = VILLAGE.originY - 1 - cy; return r >= 0 && r < VILLAGE.height && c >= 0 && c < VILLAGE.width ? VILLAGE.rows[r][c] : ' '; };
const villageWalk = (x, y) => { if (x < VILB.x0 || x > VILB.x1 || y > VILB.y1 || y < VILB.y0) return false; const ch = vAt(Math.floor(x), Math.floor(y)); return ch === ' ' ? false : ch === 'h' ? y < 2.3 : !'#WkTPbJ~'.includes(ch); };
const VANCHOR = (n, f) => { const a = VILLAGE.anchors.find(a => a.name === n); return a ? [a.x, a.y] : f; };
const VSPOTS = [['jeongja', 1.1], ['tree', 1.3], ['busbench', 1.3], ['stationery', 1.2], ['houseA', 1.0], ['houseB', 1.3], ['laundry', 1.2], ['bridge', 0.9], ['jangseung', 1.2], ['schoolsign', 1.0]]
  .map(([id, r]) => ({ id, r, at: VANCHOR(id, [0, 0]) }));
const BUS_TIMES = [7 * 60 + 10, 11 * 60 + 40, 15 * 60 + 20, 18 * 60 + 50];
const busState = () => { if (G.snowing) return -1; const now = G.hour % 24 * 60 + Math.floor(G.minute); for (const t of BUS_TIMES) { if (now >= t - 20 && now < t) return 0; if (now >= t && now < t + 10) return 1; } return -1; };
function villageLook(id) {
  const s = S().season, w = s === 0;
  return ({
    tree: ['A zelkova older than the village. A straw rope with white paper strips is tied round it.',
      w ? 'Bare branches spread like an umbrella frame against the snow.' : s === 1 ? 'Tiny new leaves, the green of rice cakes.' : s === 2 ? 'Under it the wind is a little cooler. Cicadas are going all at once.' : 'The leaves have gone rust red, and they fall on the pyeong-sang.'],
    stationery: ['The stationery shop. The shutter is down, with a note: "Closed for a while."', unlocked('freezer_on') ? 'The old freezer out front is humming again. Someone taped up a note: "Ice pops. Myeongsuk."' : 'In the old freezer out front, only faded letters that once said "ice cream".'],
    houseA: unlocked('letter_given') ? ['The persimmon-tree house. Someone has written the name on the gate plate again, carefully.', "The mailbox has been wiped clean. It's empty, and it looks like it's waiting."] : ['An empty house. The name on the gate plate has been washed away by the rain.', s === 3 ? 'Persimmons ripen on the tree by the wall, and nobody picks them.' : unlocked('letter_kept') ? 'The mailbox is empty. Hangyeol is keeping the letter until someone comes.' : 'A returned letter sticks out of the mailbox.'],
    houseB: ['A slate-roofed house. Weeds have taken the yard.', w ? 'Not a single footprint in the snow on the step.' : 'A cracked jar sits by the wall. Someone must have made jang in it once.'],
    laundry: ['The laundry stones. Women used to gather here and beat the washing with paddles.', w ? 'The creek is frozen. Washing day will wait for spring.' : 'You hear the water running over the stones.'],
    jangseung: ['Two jangseung, the village guardians: the General of Heaven and the General of Earth.', 'Their grins look stern from far away, and a little shy up close.'],
    schoolsign: [unlocked('school_path') ? '"Branch School →". The road beyond has been cleared, and you can see hopscotch lines on it.' : '"Branch School →". It closed a few years ago. The road beyond is overgrown.'],
  })[id] || [];
}
function villageRumor() {
  const s = S().season, d = G.day, u = [];
  if (G.snowing) u.push('"With this snow the bus can\'t make it over the pass. Not one came today."');
  if (G.raining) u.push('"Rain again. The creek\'ll be up by evening, mind the stepping stones."');
  if (isMarketDay(d)) u.push('"Market day, so the morning bus was packed. Grandmas with sacks to the ceiling."');
  if (isMarketDay(d + 1)) u.push('"Market\'s tomorrow, isn\'t it? They say the puffed-rice man\'s coming."');
  const bIn = s === 0 && boreumSched() ? Math.max(-1, Rt().boreumDay - d) : w2On() && !W2().moonDone ? Math.max(-1, w2Date(W2R.moon) - d) : -1;
  if (bIn >= 0 && bIn <= 3) u.push(bIn === 0 ? '"Full moon tonight. Have you cracked your nuts yet? Keeps the boils away all year."' : `"Daeboreum's in ${bIn} day(s). Somebody's got to stack the moon house."`);
  const sIn = isSpring() && !Sp().samjitDone ? SPR.samjit - springDay(d) : -1;
  if (sIn >= 0 && sIn <= 2) u.push('"Samjitnal\'s coming. The azaleas up the back hill are just right for hwajeon."');
  const mIn = isSpring() && !Sp().monaegiDone ? Math.max(0, SPR.monaegi - springDay(d)) : -1;
  if (mIn >= 0 && mIn <= 3) u.push(mIn === 0 ? '"Rice planting today! Even the dogs are out in the paddies."' : `"Rice planting in ${mIn} day(s). Better rest your back while you can."`);
  if (u.length) return u[((d % u.length) + u.length) % u.length];
  const pool = [
    ['"The creek\'s frozen solid. Perfect for the kids\' sleds."', '"Briquettes went up again, they say. Keep your floor warm anyway."', '"The bus driver says the city\'s got no snow at all. Funny, isn\'t it."'],
    ['"The seedbeds are late this year. The mornings are still cold."', '"The swallows came back to the mill\'s eaves. That means a good year, they say."', '"Who\'d have thought the old zelkova would leaf out again? Older than all of us."'],
    ['"No shade like this tree\'s. The hall\'s air conditioner can\'t beat it."', '"Better tie the pepper stakes before the monsoon."', '"The kids used to swim down at the creek. Now it\'s just the herons."'],
    ['"Persimmons all over that empty house\'s tree, and no one to pick them."', '"Good sun for drying peppers. Spread them on the hall roof, why don\'t you."', '"The zelkova\'s turning. Every year it goes red before anything else."']][s];
  return pool[(d * 7 + s) % pool.length];
}
const vSpotNear = () => G.scene === 'market' && !roomAt(G.px, G.py) ? VSPOTS.find(v => near(v.at[0], v.at[1], v.r)) : null;
function useVillageSpot(v) {
  if (v.id === 'bridge') return false;
  if (v.id === 'jeongja') {
    const stood = [G.px, G.py]; G.px = v.at[0] - 0.25; G.py = v.at[1] + 0.75; G.sitting = true;
    say('', ['(You sit in the shade of the old tree. Someone passing by stops for a word.)', villageRumor()], null,
        () => { G.sitting = false; [G.px, G.py] = stood; const m = G.hour * 60 + Math.floor(G.minute) + 30; if (m < 24 * 60) { G.hour = Math.floor(m / 60); G.minute = m % 60; } });
    return true;
  }
  if (v.id === 'busbench') {
    const st = busState(), head = 'Bus to town: ' + BUS_TIMES.map(t => `${Math.floor(t / 60)}:${String(t % 60).padStart(2, '0')}`).join('  ') + '  (written by hand, the 9:30 crossed out)';
    say('', [head + (st === 0 ? '\nThe bus is due any minute.' : st === 1 ? '\nThe bus just went by in a puff of dust. Nobody got off.' : G.snowing ? '\nA paper\'s taped on: "No buses while it snows."' : '')]);
    return true;
  }
  if (v.id === 'laundry' && S().season !== 0) sfx('water', 0.4);
  say('', villageLook(v.id)); return true;
}
const villageHint = v => v.id === 'jeongja' ? '[E] Sit under the zelkova for a while' : v.id === 'busbench' ? '[E] Read the bus timetable'
  : v.id === 'bridge' ? (S().season === 0 ? 'Stepping stones over the frozen creek.' : 'Stepping stones. One, two... hop across.') : '[E] Look';
// direction C: the Korean homestead (farm.json): plots, compost heap, things moved to map anchors
const ANCHOR = (n, fx, fy) => { const a = (MAP.anchors || []).find(a => a.name === n); return a ? [a.x, a.y] : [fx, fy]; };
const PLOTS = MAP.plots || [];
const plotAt = (x, y) => PLOTS.find(p => x >= p.x0 && x <= p.x1 && y >= p.y0 && y <= p.y1);
const POND = ANCHOR('pond', 7.05, -0.6);
const LADDER = ANCHOR('starvine', 8.25, 2.9);
const WELL = ANCHOR('well', 3.68, -0.03);
const DOOR = ANCHOR('door', -8.38, -4.54);
const COMPOST = ANCHOR('compost', 9.5, 1.5);
const CHEST = ANCHOR('storage', -3.89, -1.07);
const COTTAGE = ANCHOR('cottage', -7.75, -3.85);
const AGUNGI = ANCHOR('agungi', 1.0, 0.0), MEJURACK = ANCHOR('mejurack', -0.4, 0.0), JANGDOK = ANCHOR('jangdok', 7.0, 0.0);
const farmBlocked = (cx, cy) => 'PwWHJKBCRb|'.includes(mapAt(cx, cy));
{ const [mx, my] = ANCHOR('mina', 5.0, -2.4); VILLAGERS[2].x = mx; VILLAGERS[2].y = my; }
const ORGANIC = new Set(['Carrot', 'Potato', 'Corn', 'Strawberry', 'Sunflower', 'Pumpkin', 'Apple', 'Pear', 'Persimmon', 'Wild Garlic', 'Fern Sprout', 'Morel', 'Wild Raspberry', 'Watercress', 'Acorn', 'Rice Cake', 'Roasted Carrot', 'Baked Potato', 'Steamed Corn', 'Spring Greens', 'Soybeans']);

// ------------------------------------------------------------------ state
let G;  // game state
function newHill() { return { open: false, tree: [0, 0, 0, 0, 0, 0], fruitDay: [-1, -1, -1, -1, -1, -1], drying: [], restDay: -1 }; }
function newLake() { return { open: false, clarity: 0, released: 0, restDay: -1, forageDay: -1, forage: [] }; }
function newForest() { return { open: false, sapling: [-1, -1, -1], watered: [false, false, false], treeAwake: false, forageDay: -1, forage: [], restDay: -1 }; }
function newGame() {
  G = {
    scene: 'farm', px: ANCHOR('start', 0.9, -2.0)[0], py: ANCHOR('start', 0.9, -2.0)[1], dir: 'down', facingLeft: false, step: 0, stepT: 0,
    inv: { Hoe: 1, 'Watering Can': 1, Scythe: 1, 'Carrot Seed': 5, Apple: 3 },
    gold: 50, health: 100, hunger: 100, thirst: 100, energy: 0, heart: 20,
    day: 1, hour: 6, minute: 0, raining: false, snowing: false, water: 10,
    tiles: {}, crops: {}, cleared: [], clearedDebris: [], debrisHits: {}, openPlots: [], restedPlots: [], compostPoints: 0, compostReady: 0,
    market: { demand: 'Carrot', haggle: 0, haggled: false, sold: {} },
    log: { harvested: 0, meals: 0, exhausted: false, starved: false, drank: false },
    story: { season: 0, highest: 0, unlocks: ['guide_on'], photos: [], villagers: {}, kindness: 0, shareDay: -1, sharedToday: 0, donationDay: -1,
      fish: {}, starsDay: -1, starsTonight: 0, starsTotal: 0, benchDay: -1,
      spirit: { found: false, xp: 0, pts: [0, 0, 0, 0], forms: [] },
      forest: newForest(), lake: newLake(), hill: newHill() },
    selected: 'Hoe', warnedH: false, warnedT: false, milestones: [],
  };
  G.energy = maxEnergy();
}
const S = () => G.story;
const seasonKey = () => SEASONS[G.story.season].toLowerCase();
const has = (n, c = 1) => (G.inv[n] || 0) >= c;
function add(n, c = 1) { if (c <= 0) return; G.inv[n] = (G.inv[n] || 0) + c; if ((n === 'Sunshine Shard' || n === "Earth's Breath") && !S().spirit.found) discoverSpirit(); }
function remove(n, c = 1) { if (!G.inv[n]) return; G.inv[n] -= c; if (G.inv[n] <= 0) delete G.inv[n]; G.water = Math.min(G.water, waterCap()); }
const unlocked = k => S().unlocks.includes(k);
function unlock(k) { if (unlocked(k)) return false; S().unlocks.push(k); return true; }
function villagerProgress(id) { const p = S().villagers[id] || (S().villagers[id] = { wish: 0, met: false }); if (p.lastDay === undefined) Object.assign(p, { lastDay: -99, invited: false, chore: 0, saechamDay: -1 }); return p; }
function waterCap() { let c = 0; for (const n in G.inv) { const d = ITEMS[n]; if (d && d.tool === 'can') c = Math.max(c, d.cap); } return c; }

// spirit math (SpiritDB)
const spiritStage = s => s.xp >= 25 ? 2 : s.xp >= 8 ? 1 : 0;
function spiritDominant(s) { let b = -1, v = 0; for (let i = 0; i < 4; i++) if (s.pts[i] > v) { v = s.pts[i]; b = i; } return b < 0 ? null : COLORS[b]; }
function spiritPrism(s) { if (spiritStage(s) < 2) return false; const mn = Math.min(...s.pts), mx = Math.max(...s.pts); return mx > 0 && mn * 2 >= mx; }
function spiritForm(s) { const st = spiritStage(s), d = spiritDominant(s); if (st === 0 || !d) return 'spirit_gray'; if (spiritPrism(s)) return 'spirit_prism'; return `spirit_${d}_${st === 1 ? 'young' : 'grown'}`; }
function perk(color) { const s = S().spirit; if (!s.found) return 0; if (spiritPrism(s)) return 1; return spiritDominant(s) === color ? spiritStage(s) : 0; }
const maxEnergy = () => 100 * (0.6 + 0.4 * Math.min(1, G.heart / 100)) * (1 + 0.1 * perk('sun'));

// ------------------------------------------------------------------ assets
function loadAll() {
  return Promise.all(Object.entries(ASSETS).map(([k, src]) => new Promise(res => {
    const im = new Image(); im.onload = () => { IMG[k] = im; res(); }; im.onerror = res; im.src = src;
  })));
}

// ------------------------------------------------------------------ coordinates
function sc() {
  const r = roomAt(G.px, G.py);
  if (r) return { ww: r.w / 32, wh: r.h / 32, cx: r.originX, cy: r.originY, bg: () => 'World/room_' + r.id };   // inside a shop or the hall
  return SCENES[G.scene];
}
function ux() { return CW / sc().ww; }
function uy() { return CH / sc().wh; }
function toScreen(wx, wy) { const s = sc(); return [(wx - s.cx) * ux() + CW / 2, CH / 2 - (wy - s.cy) * uy()]; }
function toWorld(x, y) { const s = sc(); return [(x - CW / 2) / ux() + s.cx, (CH / 2 - y) / uy() + s.cy]; }
// draw a sprite at the world's own pixel size (32 px = 1 unit, same as the backgrounds); scale only for small pulses
function sprite(c, key, wx, wy, scale = 1, anchor = 'center', flip = false, alpha = 1) {
  const im = IMG[key]; if (!im) return;
  const k = Math.max(1, Math.round(uy() / 32)) * scale;
  const w = im.width * k, hh = im.height * k;
  let [x, y] = toScreen(wx, wy);
  x = Math.round(x - w / 2); y = Math.round(anchor === 'bottom' ? y - hh : y - hh / 2);
  c.save(); c.globalAlpha = alpha;
  if (flip) { c.translate(x + w, y); c.scale(-1, 1); c.drawImage(im, 0, 0, w, hh); } else c.drawImage(im, x, y, w, hh);
  c.restore();
}

// ------------------------------------------------------------------ HUD helpers
let toasts = [], announce = null, dialogue = null, panel = null, haggle = null, fishing = null;
// D-2: action poses, little bursts, the color wave (same as PlayerPixelAnimator / ActionFX / ColorWave in Unity)
let act = null, fx = [], wave = null, wavePending = null;
function doAction(kind, cx, cy) {
  const dx = cx + 0.5 - G.px, dy = cy + 0.5 - G.py;
  if (dx * dx + dy * dy > 0.04) { if (Math.abs(dx) > Math.abs(dy)) { G.dir = 'side'; G.facingLeft = dx < 0; } else G.dir = dy > 0 ? 'up' : 'down'; }
  act = { kind, t: 0.31 };
  sfx({ hoe: 'till', water: 'water', harvest: 'harvest', plant: 'plant', seed: 'plant', scythe: 'swish', hit: 'hit' }[kind] || null);
}
const FX_COLORS = { dust: ['#784f2e', '#9a6b42', '#5c3b21'], splash: ['#c0e6ff', '#58a4e4'], seed: ['#93d66a', '#fff09a'], swish: ['#e6cc74', '#93d66a'] };
function burst(type, cx, cy) {
  const cols = FX_COLORS[type], n = type === 'swish' ? 10 : type === 'seed' ? 5 : 8;
  for (let i = 0; i < n; i++) {
    const a = (i + Math.random() * 0.6) / n * Math.PI * 2, sp = type === 'seed' ? 0.6 : type === 'swish' ? 2 : 1.3;
    fx.push({ x: cx + 0.5, y: cy + (type === 'dust' ? 0.25 : 0.4), vx: Math.cos(a) * sp * (0.6 + Math.random() * 0.6), vy: (type === 'splash' ? 2.2 : 1.5) * (0.6 + Math.random() * 0.8), g: type === 'splash' ? 9 : 6, t: 0, life: 0.5, col: cols[i % cols.length] });
  }
}
function pop(cx, cy, item) { fx.push({ pop: iconKey(item), x: cx + 0.5, y: cy + 0.5, t: 0, life: 0.7 }); burst('seed', cx, cy); }
function requestWave(big) { wavePending = wavePending === 'big' || big ? 'big' : 'small'; }
const keys = {}, pressed = {};
function toast(text, dur = 3.2) {
  const ex = toasts.find(t => t.text === text); if (ex) { ex.t = dur; return; }
  toasts.push({ text, t: dur }); if (toasts.length > 4) toasts.shift();
}
function showAnnounce(text, dur = 6) { announce = { text, t: dur, born: performance.now() }; }
function say(name, lines, portrait, done) { dialogue = { name, lines, i: 0, portrait, done, choice: null, born: frame }; }
function ask(name, text, portrait, yes, no, yl = 'Yes', nl = 'No') { dialogue = { name, lines: [text], i: 0, portrait, choice: { yes, no, yl, nl }, born: frame }; }

// rich text: [#rrggbb]colored[/] segments, \n line breaks, word wrap
function richLines(text, size, maxW, base) {
  ctx.font = `${size}px ${FONT}`;
  const out = [];
  for (const para of text.split('\n')) {
    const toks = []; let color = base; const re = /\[(#[0-9a-fA-F]{6}|\/)\]/g; let last = 0, m;
    while ((m = re.exec(para))) { if (m.index > last) toks.push({ s: para.slice(last, m.index), c: color }); color = m[1] === '/' ? base : m[1]; last = re.lastIndex; }
    if (last < para.length) toks.push({ s: para.slice(last), c: color });
    let line = [], w = 0;
    for (const tk of toks) {
      for (const word of tk.s.split(/(\s+)/)) {
        if (!word) continue;
        const ww = ctx.measureText(word).width;
        if (w + ww > maxW && line.length && word.trim()) { out.push(line); line = []; w = 0; if (!word.trim()) continue; }
        line.push({ s: word, c: tk.c, w: ww }); w += ww;
      }
    }
    out.push(line);
  }
  return out;
}
function drawRich(text, x, y, size, maxW, align = 'left', base = '#f6efe2', lh = 1.3) {
  const lines = richLines(text, size, maxW, base);
  ctx.font = `${size}px ${FONT}`; ctx.textBaseline = 'top';
  lines.forEach((line, i) => {
    const total = line.reduce((a, t) => a + t.w, 0);
    let cx = align === 'center' ? x - total / 2 : align === 'right' ? x - total : x;
    for (const t of line) { ctx.fillStyle = '#1a120d'; ctx.fillText(t.s, cx + 2, y + i * size * lh + 2); ctx.fillStyle = t.c; ctx.fillText(t.s, cx, y + i * size * lh); cx += t.w; }
  });
  return lines.length * size * lh;
}
function box(x, y, w, h, fill = 'rgba(20,14,11,0.86)', border = '#c89552') {
  ctx.fillStyle = border; ctx.fillRect(x, y, w, h);
  ctx.fillStyle = fill; ctx.fillRect(x + 4, y + 4, w - 8, h - 8);
}

// ------------------------------------------------------------------ album / heart / kindness
function report(evt, arg = null) {
  for (const p of PHOTOS) {
    if (p.evt !== evt || p.season > (w2On() ? 4 : Math.max(S().season, S().highest || 0)) || S().photos.includes(p.id)) continue;
    if (p.arg && p.arg !== arg) continue;
    S().photos.push(p.id);
    const have = PHOTOS.filter(q => q.season === p.season && S().photos.includes(q.id)).length;
    toast(`[#ffd84a]New photo![/] "${p.title}" (${SEASONS[p.season]} ${have}/6)  [P] Album`);
    if (have >= 6 && unlock('album_' + p.season)) { G.gold += 300; changeHeart(5); showAnnounce(`[#ffd84a]${SEASONS[p.season]} page complete![/]\n\nEvery memory of this season is in color now.\n[#9dff9d]+300G  +5 Heart[/]`, 5); }
  }
}
function changeHeart(a, reason) {
  if (a > 0) a *= paceScale(w2On() ? 3 : S().season, G.heart);   // F-0: the heart fills one season's band at a time, slower near its top
  const before = G.heart; G.heart = Math.max(0, Math.min(Math.max(before, paceTop(w2On() ? 3 : S().season)), G.heart + a));
  if (a >= 2 && G.heart > before && reason) requestWave(false);
  if (reason && Math.abs(a) >= 0.5) toast((a > 0 ? '[#ff8fb1]♥[/]  ' : '[#9aa4c0]♡[/]  ') + reason);
  for (const [m, t] of [[30, 'Color returns...\n\nThe gray haze of the city is starting to lift.'], [50, 'Breathing again\n\nYou notice the smell of the soil and the sound of the wind.'], [75, 'Warm days\n\nThe village feels like home now.'], [100, 'Happiness rebuilt\n\nThe world is full of color again.']]) {
    if (before < m && G.heart >= m && !G.milestones.includes(m)) { G.milestones.push(m); showAnnounce(`[#ff8fb1]${t.split('\n')[0]}[/]${t.slice(t.indexOf('\n'))}`, 5); }
  }
}
function addKindness(n, fromBox) {
  if (n <= 0) return;
  if (!fromBox) S().kindness += n;
  if (S().donationDay !== G.day) { S().donationDay = G.day; changeHeart(2, 'Sharing warms your heart.'); }
  if (S().kindness >= 60 && unlock('starhill')) showAnnounce('[#ffb6d0]Word of your kindness spreads[/]\n\nGrandma Boksun whispers: "On clear nights, look for the glowing vine at the edge of your farm."\n\nStar Hill unlocked: clear nights after 20:00, top-right of the farm.', 8);
}
function useEnergy(a) {
  if (G.energy >= a) { G.energy -= a; if (G.energy < 1) G.log.exhausted = true; return true; }
  G.log.exhausted = true; toast("You're too tired... Eat something or get some sleep."); return false;
}
function eat(n) {
  const d = ITEMS[n]; if (!d || !edible(n) || !has(n)) { if (n) toast(`You can't eat ${n}.`); return; }
  remove(n); sfx(d.thirst > d.hunger ? 'gulp' : 'eat', 0.8); G.hunger = Math.min(100, G.hunger + d.hunger); G.thirst = Math.min(100, G.thirst + d.thirst);
  G.energy = Math.min(maxEnergy(), G.energy + d.hunger * 0.25); G.log.meals++; if (d.thirst > 0) G.log.drank = true;
  if (d.cat === 'Food' && d.heart > 0) report('eat_cooked', n);
  if (d.heart > 0) changeHeart(d.heart);
  toast(`Ate ${n}.` + (d.heart > 0 ? `  [#ff8fb1]+${d.heart} Heart[/]` : ''));
}
function sellPrice(n) {
  const d = ITEMS[n]; if (!canSell(n)) return 0;
  let p = d.sell; if (n === G.market.demand) p *= 1.5; p *= 1 + G.market.haggle;
  p *= Math.max(0.5, 1 - 0.04 * (G.market.sold[n] || 0)); return Math.max(1, Math.round(p));
}
function addGold(a) { if (a > 0) sfx('coin', 0.9, 0.02); G.gold = Math.max(0, G.gold + a); if (G.gold >= 1000) report('gold1000'); }

// ------------------------------------------------------------------ hotbar
function hotbarItems() { return Object.keys(G.inv).filter(inHotbar).sort((a, b) => sortKey(a) - sortKey(b)); }
let hotOffset = 0;
function selectIndex(i) {
  const items = hotbarItems(); if (!items.length) return;
  i = ((i % items.length) + items.length) % items.length; G.selected = items[i];
  if (i < hotOffset) hotOffset = i; if (i >= hotOffset + 8) hotOffset = i - 7;
  const d = ITEMS[G.selected]; if (d && d.desc) toast(`${G.selected}: ${d.desc}`, 2.2);
}
function selectedItem() { if (!has(G.selected)) { const it = hotbarItems(); G.selected = it[0] || null; } return G.selected; }

// ------------------------------------------------------------------ farm actions (CropManager)
const tileAt = (x, y) => G.tiles[x + ',' + y];
const debrisCleared = (x, y) => G.clearedDebris.includes(x + ',' + y);
// soil you can till: the old field, open soil on the map, and plot cells you have cleared
const plotOpen = p => p && (p.startOpen || G.openPlots.includes(p.id));
const plotRested = p => p && G.restedPlots.includes(p.id);
const plotCost = p => Math.max(2, Math.floor(((p.x1 - p.x0 + 1) * (p.y1 - p.y0 + 1) + 2) / 3));
function tillable(x, y) { return plotOpen(plotAt(x, y)); }
function debrisAt(x, y) {
  const ch = G.scene === 'forest' ? forestAt(x, y) : mapAt(x, y);
  return (isDebris(ch) || ch === 'L') && !debrisCleared(x, y) ? ch : null;
}
const debrisHitsFor = ch => ch === 'k' ? 2 : ch === 'o' || ch === 'L' ? 3 : 1;
const debrisKey = (ch, x, y) => ch === 'k' ? 'stump' : ch === 'o' ? 'boulder' : ch === 'L' ? 'forest_log' : 'weeds_' + (Math.abs(x + y) % 2);
let debrisPunch = {};
// clearing: weeds (scythe or hoe, 2 energy); stumps, boulders and forest logs (mattock, 4 energy a swing)
function hitDebris(x, y, ch, d) {
  const k = x + ',' + y;
  if (ch === 'g') {
    if (d.tool !== 'scythe' && d.tool !== 'hoe') { toast('Weeds. Cut them with a scythe or dig them out with a hoe.', 2.5); return; }
    if (!useEnergy(2)) return; clearDebris(x, y); return;
  }
  if (d.tool !== 'mattock') {
    const what = ch === 'k' ? 'An old stump.' : ch === 'o' ? 'A heavy boulder.' : 'A fallen log blocks the way.';
    toast(has('Mattock') ? `${what} Use the mattock.` : `${what} You need a mattock. (Market, or craft: 5 Wood + 5 Stone)`, 3); return;
  }
  const need = debrisHitsFor(ch); let left = Math.min(G.debrisHits[k] ?? need, need);
  if (!useEnergy(4)) return;
  left--; debrisPunch[k] = 1;
  if (left > 0) { G.debrisHits[k] = left; toast(ch === 'k' ? `The roots creak... (${left} more)` : ch === 'L' ? `The log rolls a little... (${left} more)` : `The boulder shifts... (${left} more)`, 1.2); return; }
  delete G.debrisHits[k];
  if (ch === 'k') { add('Wood', 2); toast('You pulled out the old stump. +2 Wood', 2); }
  else if (ch === 'L') { add('Wood', 3); toast('You cleared the fallen log. The path is open. +3 Wood', 2.5); G.clearedDebris.push(k); return; }
  else { add('Stone', 2); if (Math.random() * 100 < 10 * (0.5 + G.heart / 100)) { add("Earth's Breath"); toast("[#ffe28a]Earth's Breath was sleeping under the boulder![/]"); } else toast('You rolled the boulder away. +2 Stone', 2); }
  clearDebris(x, y);
}
function clearDebris(x, y) {
  G.clearedDebris.push(x + ',' + y);
  const done = MAPCELLS.filter(([cx, cy, ch]) => isDebris(ch) && debrisCleared(cx, cy)).length, before = Math.floor((done - 1) * 4 / DEBRIS_TOTAL), after = Math.floor(done * 4 / DEBRIS_TOTAL);
  if (after === before) return;
  if (done >= DEBRIS_TOTAL) { toast("[#ffe28a]The old field is completely cleared. It's all yours now![/]", 4); changeHeart(5, 'You brought the old field back to life.'); }
  else toast(`The old field is ${after * 25}% cleared. (${done}/${DEBRIS_TOTAL})`, 3);
}
const cropAt = (x, y) => G.crops[x + ',' + y];
const mature = c => c.days >= CROPS[c.id].days;
function cellsFor(cx, cy, tier) { return tier >= 2 ? [[cx, cy], [cx - 1, cy], [cx + 1, cy]] : [[cx, cy]]; }
function harvestCell(x, y) {
  const c = cropAt(x, y); const def = CROPS[c.id]; const blessed = c.blessed, rich = c.rich; const n = (def.amount || 1) + (blessed ? 1 : 0) + (rich ? 1 : 0);
  if (def.regrow) { c.days = def.days - def.regrow; c.blessed = false; c.rich = false; } else delete G.crops[x + ',' + y];
  add(def.harvest, n); G.log.harvested += n; pop(x, y, def.harvest);
  toast(`Harvested ${def.harvest} x${n}` + (blessed ? '  [#ffd84a](golden!)[/]' : '') + (rich ? '  [#c9a46a](rested soil +1)[/]' : ''));
  report('harvest', def.harvest); if (blessed) { report('golden'); changeHeart(3, 'A golden harvest!'); }
  else if (G.log.harvested === n) changeHeart(1, 'Your first harvest of the day.');
  if (def.harvest === 'Sunflower') changeHeart(2 * n, 'The sunflower makes you smile.');
}
function worldClick(wx, wy) {
  if (G.scene !== 'farm' && G.scene !== 'forest' && G.scene !== 'sunset') return;
  const cx = Math.floor(wx), cy = Math.floor(wy);
  if (Math.hypot(G.px - (cx + 0.5), G.py - (cy + 0.5)) > 3.5) { toast("That's too far away. Walk closer.", 1.5); return; }
  const item = selectedItem(); const d = ITEMS[item] || {};
  const spot = G.scene === 'forest' ? FSPOTS.findIndex(([x, y]) => x === cx && y === cy) : -1;
  const tree = G.scene === 'sunset' ? HTREES.findIndex(([x, y]) => x === cx && y === cy) : -1;
  if (tree >= 0) { useTree(tree, item, d); return; }
  if (G.scene === 'sunset') return;
  if (spot >= 0) { useSpot(spot, item, d); return; }
  if (item === 'Acorn') { toast('Acorns want to grow in a forest clearing. Look for the ring of pebbles.'); return; }
  const deb = debrisAt(cx, cy); if (deb) { hitDebris(cx, cy, deb, d); return; }
  const plot = G.scene === 'farm' ? plotAt(cx, cy) : null;
  if (plot && !plotOpen(plot)) {
    const have = G.inv.Compost || 0, cost = plotCost(plot);
    if (item !== 'Compost') { toast(`This plot has gone gray and hard. Spread ${cost} bags of compost on it to bring it back. (You have ${have})`, 3.5); return; }
    if (have < cost) { toast(`Not enough compost. This plot needs ${cost} bags. (You have ${have})`, 3); return; }
    remove('Compost', cost); G.openPlots.push(plot.id); if (!G.restedPlots.includes(plot.id)) G.restedPlots.push(plot.id);
    changeHeart(2); toast('The gray crust crumbles away. Dark, soft soil breathes again. (+2 Heart, rested soil)', 4); return;
  }
  if (item === 'Compost') { toast('Spread compost on a gray, hardened plot to bring it back.', 2.5); return; }
  if (d.tool === 'scythe') {
    const ripe = []; for (let dx = -1; dx <= 1; dx++) for (let dy = -1; dy <= 1; dy++) { const c = cropAt(cx + dx, cy + dy); if (c && mature(c)) ripe.push([cx + dx, cy + dy]); }
    if (!ripe.length) { toast('Nothing is ripe here yet.'); return; }
    if (!useEnergy(2)) return; ripe.forEach(([x, y]) => harvestCell(x, y)); doAction('hoe', cx, cy); burst('swish', cx, cy); return;
  }
  const crop = cropAt(cx, cy);
  if (crop && mature(crop)) { harvestCell(cx, cy); doAction('harvest', cx, cy); return; }
  if (d.tool === 'hoe') {
    const t = cellsFor(cx, cy, d.tier).filter(([x, y]) => tillable(x, y) && !debrisAt(x, y) && !tileAt(x, y));
    if (!t.length) { toast(tileAt(cx, cy) ? 'This ridge is already tilled. Plant a seed here!' : 'You can only farm on the ridges of an open plot.'); return; }
    if (!useEnergy((d.tier >= 2 ? 6 : 4) * (unlocked('favor_hoe') ? 0.6 : 1))) return; t.forEach(([x, y]) => G.tiles[x + ',' + y] = { wet: false }); doAction('hoe', cx, cy); burst('dust', cx, cy);
  } else if (d.tool === 'can') {
    if (G.water <= 0) { toast('Your watering can is empty. Refill it at the well (E).'); return; }
    const t = cellsFor(cx, cy, d.tier).filter(([x, y]) => { const tl = tileAt(x, y); const c = cropAt(x, y); return tl && (!tl.wet || (c && !c.watered)); });
    if (!t.length) { toast(tileAt(cx, cy) ? 'This spot is already watered.' : 'Water tilled soil or crops.'); return; }
    if (!useEnergy(2)) return; G.water--;
    t.forEach(([x, y]) => { tileAt(x, y).wet = true; const c = cropAt(x, y); if (c) c.watered = true; }); doAction('water', cx, cy); burst('splash', cx, cy);
    if (G.water === 0) toast('The watering can is empty now.');
  } else if (d.cat === 'Seed') {
    if (!tileAt(cx, cy)) { toast('Till the soil with a hoe first.'); return; }
    if (crop) { toast('Something is already growing here.'); return; }
    const def = CROPS[d.crop];
    if (G.story.season < def.season) { toast(`It's still ${SEASONS[G.story.season]} in your heart. ${def.harvest} needs ${SEASONS[def.season]}.`); return; }
    if (!useEnergy(1)) return; remove(item); const rich = plotRested(plotAt(cx, cy)); G.crops[cx + ',' + cy] = { id: d.crop, days: 0, watered: tileAt(cx, cy).wet, blessed: false, rich }; doAction('harvest', cx, cy); burst('seed', cx, cy);
    if (rich && !G.richHint) { G.richHint = true; toast('This plot rested overnight. The soil is rich: crops planted today give +1 on their first harvest.', 4); }
  } else if (d.cat === 'Special' && item !== 'Star Fragment') {
    if (!crop) { toast('Use it on a growing crop.'); return; }
    if (item === "Earth's Breath") { crop.days++; toast("The crop breathes in the earth's energy and grows!"); }
    else { if (crop.blessed) { toast('Already glowing with sunlight.'); return; } crop.blessed = true; toast('Warm sunlight wraps around the crop.'); }
    remove(item);
  } else if (edible(item)) toast('Right-click or press F to eat.', 2);
}

// ------------------------------------------------------------------ forest (map stage 3)
const F = () => S().forest;
// regions built next to the farm (the exit name on the farm map -> its map and whether it's open)
const REGIONS = {
  Forest: { map: FOREST, open: () => F().open, scene: 'forest', line: 'The air turns cool and green. You step into the forest.' },
  Lake: { map: LAKE, open: () => Lk().open, scene: 'lake', line: 'The reeds rustle as you pass. The air smells of water.' },
  Hill: { map: HILL, open: () => Hl().open, scene: 'sunset', line: 'Leaves crunch underfoot. The path climbs toward the sunset.' },
};
const areaOpen = to => !!REGIONS[to] && REGIONS[to].open();
function vmapOpen(id) {
  if (id === 'forest') return F().open; if (id === 'lake') return Lk().open; if (id === 'hill') return Hl().open;
  if (id === 'starhill') return unlocked('starhill'); return true;
}
function vmapStatus(id) {
  const open = vmapOpen(id);
  if (id === 'farm') { const plots = MAP.plots || []; return `Plots ${plots.filter(p => p.startOpen || G.openPlots.includes(p.id)).length}/${plots.length} open`; }
  if (id === 'market') { if (isMarketDay(G.day)) return 'Market day today!'; const n = daysUntilMarket(G.day); return n === 1 ? 'Market day tomorrow' : `Market day in ${n} days`; }
  if (id === 'forest') return open ? `Clearings ${forestRestored()}/3` + (F().treeAwake ? ' · the zelkova is awake' : '') : 'When spring comes to your heart';
  if (id === 'lake') return open ? (lakeClear() ? 'Clear all the way down' : `Clear parts ${lakeZonesClear()}/${LAKE_THRESH.length}`) : 'When summer comes to your heart';
  if (id === 'hill') return open ? `Fruit trees ${hillRevived()}/6` : 'When autumn comes to your heart';
  if (id === 'starhill') return open ? 'Clear nights after 20:00' : `Keep sharing (kindness ${S().kindness}/60)`;
  return '';
}
const vmapWho = id => id === 'market' ? VILLAGERS.filter(v => v.scene === 'market' && vHere(v)).map(v => v.name).join(' · ') : id === 'farm' ? VILLAGERS.filter(v => v.scene === 'farm').map(v => v.name).join(' · ') : '';
function vmapHere() {
  const sc = G.scene;
  if (sc === 'market' || sc === 'haggle') return 'market';
  if (sc === 'forest') return 'forest'; if (sc === 'lake') return 'lake'; if (sc === 'sunset') return 'hill'; if (sc === 'hill') return 'starhill';
  return 'farm';
}
const forestRestored = () => F().sapling.filter(s => s >= 3).length;
function forestCheckOpen() { if (F().open || S().season < 1) return false; F().open = true; unlock('forest_open'); return true; }
function forageCount() { return S().season === 0 ? 2 : Math.min(7, 3 + Math.floor(G.heart / 25)); }
function rollForage() {
  const f = F(); f.forageDay = G.day; f.forage = [];
  const pool = FORAGE_SPOTS.slice(); const wantAcorn = f.sapling.some(s => s < 0) && !has('Acorn');
  for (let k = 0; k < Math.min(pool.length, forageCount()); k++) {
    const [x, y] = pool.splice(Math.floor(Math.random() * pool.length), 1)[0];
    const roll = Math.random() * 100; const item = wantAcorn && k === 0 ? 'Acorn' : S().season === 1 ? (roll < 35 ? 'Wild Garlic' : roll < 60 ? 'Fern Sprout' : roll < 90 ? 'Azalea' : 'Morel') : roll < 45 ? 'Wild Garlic' : roll < 80 ? 'Fern Sprout' : 'Morel';   // F-1: azaleas in spring
    f.forage.push([x, y, item]);
  }
}
// morning: saplings watered yesterday (or rained on) grow one step; three restored clearings wake the old tree
function forestMorning(lines) {
  let delta = 0, headline = null;
  if (forestCheckOpen()) headline = "[#ffb6d0]The gray thorns on the forest path have bloomed into an arch.[/]\nThe forest west of the farm is open.";
  const f = F(); if (!f.open) return [0, null];
  for (let i = 0; i < 3; i++) {
    if (f.sapling[i] >= 0 && f.sapling[i] < 3 && (f.watered[i] || G.raining)) { f.sapling[i]++; if (f.sapling[i] === 3) { delta += 3; lines.push(`Color came back to the ${CLEARING_NAMES[i]} clearing  [#9dff9d]+3[/]`); } }
    f.watered[i] = false;
  }
  if (!f.treeAwake && forestRestored() === 3) { f.treeAwake = true; delta += 5; lines.push('The old zelkova woke up  [#9dff9d]+5[/]'); headline = '[#ffb6d0]Overnight, the old zelkova on the back hill woke up.[/]\nColor is flowing back into the whole forest.'; }
  rollForage();
  return [delta, headline];
}
function useSpot(i, item, d) {
  const f = F(), stage = f.sapling[i], name = CLEARING_NAMES[i];
  if (stage < 0) {
    if (item !== 'Acorn') { toast(`A ring of pebbles in the ${name} clearing. An acorn could grow here.`); return; }
    if (!useEnergy(1)) return; remove('Acorn'); f.sapling[i] = 0; f.watered[i] = false; toast('You planted the acorn. Water it every day and it will grow.');
    { const m = VILLAGERS.find(x => x.id === 'mina'); if (vNext(m)?.kind === 'Acorn' && vReady(m)) finishChapter(m); }   // F-1: Mina's acorn
    return;
  }
  if (stage >= 3) { toast(`The young oak is doing well. The ${name} clearing is full of color again.`); return; }
  if (d.tool === 'can') {
    if (f.watered[i]) { toast("It's already had water today.", 2); return; }
    if (G.water <= 0) { toast('Your watering can is empty. The spring or the well can fill it.'); return; }
    if (!useEnergy(2)) return; G.water--; f.watered[i] = true; toast(stage === 0 ? 'The soil soaks up the water.' : 'The sapling drinks the water.', 2); return;
  }
  toast(`${['An acorn is sleeping in the soil.', 'A tiny sprout is peeking out.', 'The sapling is getting taller.'][stage]} (${stage}/3) Water it every day.`);
}

// ------------------------------------------------------------------ lake (map stage 4-1)
const Lk = () => S().lake;
const lakeZones = () => LAKE_THRESH.filter(t => Lk().clarity >= t).length;
const lakeClear = () => Lk().clarity >= LAKE_THRESH[2];
const lakeZonesClear = () => LAKE_THRESH.filter(t => Lk().clarity >= t).length;
function lakeCheckOpen() { if (Lk().open || S().season < 2) return false; Lk().open = true; unlock('lake_open'); return true; }
function rollLakeForage() {
  const l = Lk(); l.forageDay = G.day; l.forage = [];
  const pool = LFORAGE_SPOTS.slice(); const n = S().season === 0 ? 2 : Math.min(6, 2 + Math.floor(G.heart / 25));
  for (let k = 0; k < Math.min(pool.length, n); k++) { const [x, y] = pool.splice(Math.floor(Math.random() * pool.length), 1)[0]; l.forage.push([x, y, Math.random() < 0.55 ? 'Wild Raspberry' : 'Watercress']); }
}
function lakeCatch(roll) {
  const koi = 0.02 + 0.05 * G.heart / 100; if (roll < koi) return 'Golden Koi'; roll -= koi;
  if (roll < 0.06) return 'Old Boot'; roll -= 0.06;
  if (lakeZones() >= 2) { if (roll < 0.10) return 'Glassfish'; roll -= 0.10; }
  if (G.hour >= 19 || G.hour < 5) { if (roll < 0.25) return 'Moonfin'; roll -= 0.25; }
  return roll < 0.40 ? 'Bluegill' : 'Carp';
}
function clearLake(count, points) {
    const l = Lk(), before = lakeZones(), wasClear = lakeClear(); l.released += count; l.clarity += points;
    for (let z = before; z < lakeZones(); z++) changeHeart(3, `The ${LAKE_ZONES[z]} runs clear and blue again.`);
    if (!wasClear && lakeClear()) { changeHeart(5, 'The whole lake is clear.'); showAnnounce('[#8fd0ff]The lake is clear[/]\n\nYou can see the pebbles on the bottom.\nWhen night falls, fireflies come out over the water.', 6); }
}
function releaseFish() {
  const parts = [], l = Lk(); let count = 0, points = 0;
  for (const f of RELEASABLE) { const n = G.inv[f] || 0; if (!n) continue; parts.push(`${f} x${n}`); count += n; points += n * FISH_POINTS[f]; }
  if (!count) { const next = LAKE_THRESH.find(t => l.clarity < t); toast(lakeClear() ? 'The lake is clear and calm. You can still let fish go here anytime.' : `Stone steps down to the gray water. Catch some fish and let them go here. (${next - l.clarity} to the next part)`, 3.5); return; }
  ask('The lake', `Let these fish go?\n${parts.join(', ')}\n[#c8c0b0](Golden Koi stays with you)[/]`, null, () => {
    for (const f of RELEASABLE) delete G.inv[f];
    toast(`The fish slip back into the water. The lake feels a little lighter. (+${points})`);
    clearLake(count, points);
    if (minaAtSteps()) finishChapter(VILLAGERS.find(v => v.id === 'mina'));   // F-2b
  }, null, 'Let them go', 'Keep them');
}

// ------------------------------------------------------------------ Sunset Hill (map stage 4-2)
const Hl = () => S().hill;
const hillRevived = () => Hl().tree.filter(t => t >= 2).length;
function hillCheckOpen() { if (Hl().open || S().season < 3) return false; Hl().open = true; unlock('hill_open'); return true; }
const hasFruit = i => Hl().tree[i] >= 2 && S().season !== 0 && Hl().fruitDay[i] >= 0 && G.day >= Hl().fruitDay[i];
function useTree(i, item, d) {
  const h = Hl(), [, , k] = HTREES[i], kind = KIND[k];
  if (h.tree[i] === 0) {
    if (d.tool !== 'scythe') { toast(`An old ${kind} tree, gray and tangled. Prune it with a scythe first.`); return; }
    if (!useEnergy(4)) return; h.tree[i] = 1; toast(`You cut back the dead branches. The ${kind} tree looks lighter. (It needs Earth's Breath now.)`, 3.5); return;
  }
  if (h.tree[i] === 1) {
    if (item !== "Earth's Breath") { toast(`The pruned ${kind} tree is waiting. Give it Earth's Breath to wake it up.`); return; }
    remove("Earth's Breath"); h.tree[i] = 2; h.fruitDay[i] = G.day + 3; changeHeart(2, `The old ${kind} tree woke up. Color spreads around it.`);
    if (hillRevived() === 6) { changeHeart(5, 'The whole orchard is alive again.'); showAnnounce('[#ffb070]The orchard is alive again[/]\n\nApples, pears and persimmons, all in color.\nThe hill glows in the evening light.', 6); }
    return;
  }
  if (hasFruit(i)) { h.fruitDay[i] = G.day + 3; add(FRUIT[k], 2); toast(`You picked 2 ${FRUIT[k]}.` + (k === 'K' ? ' (Hang them on the drying rack!)' : '')); }
  else toast(S().season === 0 ? "It's resting through the cold. No fruit in winter." : `No fruit yet. Come back in ${Math.max(1, h.fruitDay[i] - G.day)} day(s).`);
}
function useRack() {
  const h = Hl(); const ready = h.drying.filter(d => G.day >= d).length; h.drying = h.drying.filter(d => G.day < d);
  if (ready) add('Dried Persimmon', ready);
  const hang = Math.min(G.inv.Persimmon || 0, 8 - h.drying.length);
  for (let k = 0; k < hang; k++) h.drying.push(G.day + 3);
  if (hang) remove('Persimmon', hang);
  toast(ready && hang ? `You took down ${ready} Dried Persimmon and hung up ${hang} more.` : ready ? `You took down ${ready} Dried Persimmon. Chewy and sweet!` :
    hang ? `You hung up ${hang} persimmon(s). They'll be dried in 3 days.` : h.drying.length ? `The persimmons are still drying. (${h.drying.length} on the rack)` : 'A drying rack. Hang persimmons here and wait a few days.');
}
const fieldCleared = () => MAPCELLS.filter(([x, y, ch]) => isDebris(ch) && debrisCleared(x, y)).length / DEBRIS_TOTAL;
const allVillagers = () => VILLAGERS.every(vRestored);
function panoramaLayers() {
  const s = S(), farm = fieldCleared() >= 0.75, forest = s.forest.treeAwake, lake = lakeClear(), village = allVillagers(), home = unlocked('ending_seen'), orchard = hillRevived() === 6;
  const L = ['pano_base'];
  if (farm && forest && lake && village && home && orchard) L.push('pano_land', 'pano_mountains');
  if (forest) L.push('pano_forest'); if (lake) L.push('pano_lake'); if (village) L.push('pano_village');
  if (farm) L.push('pano_farm'); if (home) L.push('pano_home'); if (orchard) L.push('pano_orchard');
  const mark = (ok, n) => ok ? `[#ffd84a]${n}[/]` : `[#8a8a92]${n}[/]`;
  return [L, [mark(farm, 'The old field'), mark(forest, 'The forest'), mark(lake, 'The lake'), mark(village, 'The village'), mark(orchard, 'The orchard'), mark(home, 'Home')].join('   ')];
}
// F-4a: the ending at home and the housewarming (EndingState.cs, EndingScenes.cs, Credits.cs)
const ET = {
  letter1: "Morning light slips through the window. On the desk: one more letter from the city. The handwriting is your old team lead's.",
  letter2: "\"I knew you were having a hard time back then, and I pretended not to see it. I'm sorry. I should have said so first.\"",
  letter3: "\"Your desk is still empty. I'm not telling you to come back. I just wanted to know how you are. Are you eating?\"",
  letter4: "You read it twice. Your stomach doesn't drop the way it used to. You take out a pen.",
  ask: "What will you write back?",
  opt_stay: "I'm staying here.",
  opt_visit: "I'll come up now and then.",
  opt_unsure: "I don't know yet.",
  rep_stay: "\"I'm staying here. Please give my desk to someone who needs it. I'm eating well. Don't skip your meals either.\"",
  rep_visit: "\"I'll come up now and then. Two days a month, for work that doesn't mind being done slowly. My home is here.\"",
  rep_unsure: "\"I don't know yet. I'll think about it again in spring. It's strange, but writing 'I don't know' doesn't scare me at all.\"",
  sealed: "You seal the envelope and look up. There are things in this room you never noticed arriving. When did they all get here?",
  look: "Five things a year left behind. [E] Look at each of them",
  crock_name: "A small crock",
  prints_name: "Photographs on a string",
  balsam_name: "A jar of seeds",
  chilies_name: "A rope of chilies",
  rice_name: "A sack of rice",
  crock_yes: "The first doenjang you made yourself. You were so sure it had gone wrong that you called Grandma Boksun over at night. \"That's not rot, dear. That's how it lives.\"",
  crock_no: "Doenjang from Grandma Boksun. \"Eat this until you make your own.\" She never said when that had to be.",
  prints_yes: "In the first ones there's a carrot, a bowl, a bed. Further along the string there are people. You don't remember when that changed.",
  prints_no: "The neighbors gave you these, one at a time. You look for yourself in the pictures and find a place left open at the edge of every one.",
  balsam_yes: "Balsam seeds, and the thread from that night. The color on your nails is down to a thin moon now. Until the first snow: \"{0}\".",
  balsam_no: "Balsam seeds from Mina, and a roll of red thread. \"Next summer. You promised.\" You don't remember promising. You will, though.",
  chilies_yes: "Three days of sun on your own mat. And one shower, and somebody running past your gate to save them.",
  chilies_no: "Somebody hung these here while you were out. Nobody will say who. They're all looking at Mr. Dongsu.",
  rice_yes: "Rice from the big paddy. With the seedlings you planted one more thing that day: \"{0}\". It took all year, and it came up slowly.",
  rice_no: "Your share of the big paddy. \"I didn't do anything,\" you said, and the village head wrote your name on the sack anyway.",
  left: "The color comes back around it. ({0}/5)",
  done: "[#ffb6d0]The last color was yours[/]\n\nThe paper window fills with light. The quilt blushes red. The mother-of-pearl shimmers.\nNobody painted these walls. You lived here for a year, that's all.\n\nThere will be gray days again. But now you know where to sit down.",
  hint_home: "Hangyeol says there's a letter waiting for you at home.",
  heart_done: "You're home.",
  cast_first: "Good news from Hangyeol: the house by the field has its color back. That calls for a housewarming! Tonight from five. Nobody bring anything fancy. Mrs. Myeongsuk, that means you.",
  cast_again: "The housewarming at the house by the field is still on. Tonight from five. The table isn't going anywhere.",
  j_letter: "A letter is waiting at home",
  j_look: "At home: look at what the year left ({0}/5)",
  j_party: "Housewarming at home, from five in the evening",
  party_hint: "Everyone is already sitting down. [E] Sit with them",
  p_mayor: "There's the owner of the house! Here. Toilet paper! So your life unrolls smoothly. That's how it's done!",
  p_myeong: "Laundry soap, so your luck bubbles over. ...What? Yes, it's from my shop. Of course it's from my shop. Where else would I buy it?",
  p_theo: "(He puts up a shelf. It fits the wall to the millimeter.) ...When did I measure it? A while ago. I was passing by.",
  p_mina: "I drew us! That's Grandma, that's me, that's Uncle. And this one's you. I ran out of paper so you're holding my hand.",
  p_hangyeol: "In my delivery book this house has always said \"empty\". I crossed it out this morning and wrote your name. I practiced first, so the writing's nice.",
  p_rosa: "You own one table for one person, so I brought mine. (The village head, who carried it, says nothing.) Sit, sit. It's getting cold.",
  r_stay: "So you're staying. (He's quiet for a bit, which is rare.) Good. I already put you on the snow-shoveling list. For three winters.",
  r_visit: "Two days a month? Then tell me the day before and I'll pack you something for the train. And bring back city bread. That's the fare.",
  r_unsure: "Not knowing is fine. I've lived here seventy years and I still don't know. You eat, you sleep, and one day you notice you've stayed.",
  toast_ask: "Everyone looks at you. They want you to say something.",
  t_thanks: "Thank you for coming.",
  t_more: "There's more rice. Eat up.",
  t_none: "(Nothing comes out.)",
  ta_thanks: "Thank you for having us, dear. It's been a long time since there was a light in this house. We could see it from the lane.",
  ta_more: "Listen to that! \"Eat up,\" they say! (She laughs until she has to wipe her eyes.) That's my line. You've been here too long.",
  ta_none: "(Nobody hurries you. Somebody puts a piece of pancake on your rice. Then somebody else does.) That's all right. Eat first.",
  p_photo: "(Hangyeol props a phone against the stew pot and runs back. Three, two...) \"Wait, my eyes were closed!\" \"They're always closed.\" \"One more!\"",
  note: "Housewarming. Seven people around one table. When they left, the room stayed warm for a long time.",
  again: "Look through the year again?",
  yes: "Look",
  no: "Not now",
  c_winter: "Winter",
  cw_yes: "You got off the last bus with one bag.\nTo the moon house you tied: \"{0}\".",
  cw_no: "You got off the last bus with one bag.\nSomeone had already lit the floor.",
  c_spring: "Spring",
  cs_yes: "You planted a paddy, one handful at a time.\nAnd in yourself: \"{0}\".",
  cs_no: "The neighbors planted the paddy, one handful at a time.\nYou learned the way to the back hill.",
  c_summer: "Summer",
  cu: "It rained for days, and nobody asked you to hurry.\nYou put your feet in the creek.",
  c_autumn: "Autumn",
  ca: "What everyone planted, everyone cut.\nThere is a letter in the ground, next to the kimchi.",
  e_rosa: "The mill starts at six. She says good morning to the old machine first.",
  e_theo: "The forge is lit three days a week. On Sundays the phone rings, and he picks up on the first ring.",
  e_mina: "She is teaching the dokkaebi fire to read. It is not going well.",
  e_myeong: "Happy Mart is closed on some Wednesdays. The sign says why, every time, with a drawing of a wave.",
  e_mayor: "He rings the bell at five. Some days he is the first to stop working.",
  e_hangyeol: "No longer gets lost. Takes the long way anyway.",
  c_me: "And you",
  m_stay: "You're on the snow-shoveling list for three winters.",
  m_visit: "Two days a month you take the train. You always come back with bread.",
  m_unsure: "You still don't know. You bought a second pair of rubber boots, though.",
  c_made: "Moonhouse",
  c_fonts: "Fonts: Galmuri11, Pixelify Sans (SIL Open Font License 1.1)\nMade with Unity",
  c_maker: "Made by {0}",
  c_end: "Thank you for playing",
  c_end2: "Life in the village goes on.\nTomorrow morning there will be a broadcast again.",
  c_next: "[E] / Space / click: next",
};
const et = (k, a) => ET[k].replace('{0}', a);
const En = () => { if (!S().ending) S().ending = { reply: null, kept: [], partyDay: -1, partyDone: false }; return S().ending; };
const THINGS = ['crock', 'prints', 'balsam', 'chilies', 'rice'], hpx = (x, y) => [(x - 144) / 32, (81 - y) / 32];
const THING_AT = [hpx(59, 56), hpx(112, 44), hpx(145, 44), hpx(177, 44), hpx(242, 58)], MY_SEAT = hpx(150, 112), TABLE_AT = hpx(150, 108);
const HOME_SEATS = { rosa: [121, 75], myeong: [140, 73], mayor: [160, 73], hangyeol: [179, 75], theo: [100, 90], mina: [201, 91] };
const endingReady = () => !unlocked('ending_seen') && !En().reply && !!Au().gimjangDone && (allVillagers() || sumDay() >= 25);
const lookingHome = () => !!En().reply && En().kept.length < 5;
const partyNow = () => En().partyDay >= 0 && !En().partyDone && G.day >= En().partyDay && G.hour >= 17 && G.hour < 22;
function startHomeEnding() {
  say('', [ET.letter1, ET.letter2, ET.letter3, ET.letter4], null, () => choose(ET.ask, [ET.opt_stay, ET.opt_visit, ET.opt_unsure], i => {
    const id = ['stay', 'visit', 'unsure'][i]; En().reply = id; if (id === 'stay') unlock('chose_village'); sfx('page', 0.8);
    say('', [ET['rep_' + id], ET.sealed], null, () => { toast(ET.look, 5); save(); });
  }));
}
function thingLine(id) {
  const yes = { crock: (Jg().madeD || 0) > 0, prints: S().photos.length >= 12, balsam: !!Su().dyeWish, chilies: !!Au().matUsed, rice: !!Sp().hope }[id];
  return et(id + (yes ? '_yes' : '_no'), id === 'balsam' ? DYE_WISH[Su().dyeWish] : HOPES[Sp().hope]);
}
function lookAt(id) {
  const e = En(), first = !e.kept.includes(id); if (first) e.kept.push(id); const all = first && e.kept.length === 5;
  if (all) e.partyDay = G.day + 1; if (first) { sfx('harvest'); requestWave(all); }
  say(ET[id + '_name'], [thingLine(id)], null, () => {
    if (id === 'prints' && e.partyDone) { ask(ET.prints_name, ET.again, null, showCredits, null, ET.yes, ET.no); return; }
    if (!first) return; if (!all) { toast(et('left', e.kept.length), 2.5); return; }
    unlock('ending_seen'); changeHeart(5, ET.heart_done); showAnnounce(ET.done, 20); save();
  });
}
function homeSpot() {   // [text, use] at home
  if (partyNow() && near(MY_SEAT[0], MY_SEAT[1], 1.5)) return [ET.party_hint, party];
  if (!En().reply) return null; let b = -1, bd = 0.75;
  THING_AT.forEach(([x, y], i) => { const d = Math.hypot(G.px - x, G.py - y); if (d < bd) { bd = d; b = i; } });
  return b < 0 ? null : ['[E] ' + ET[THINGS[b] + '_name'], () => lookAt(THINGS[b])];
}
function party() {
  const e = En(); [G.px, G.py] = MY_SEAT; G.sitting = true; const w = { stay: 'mayor', visit: 'myeong', unsure: 'rosa' }[e.reply];
  talkChain([...['rosa', 'mayor', 'myeong', 'theo', 'mina', 'hangyeol'].map(id => [vName(id), [ET['p_' + id]], vFace(id)]), [vName(w), [ET['r_' + e.reply]], vFace(w)]], () =>
    choose(ET.toast_ask, [ET.t_thanks, ET.t_more, ET.t_none], i => { e.toast = ['thanks', 'more', 'none'][i];
      talkChain([[vName('rosa'), [ET['ta_' + e.toast]], vFace('rosa')], ['', [ET.p_photo], null]], () => {
        G.sitting = false; [G.px, G.py] = hpx(150, 122); e.partyDone = true; passTime(120); G.hunger = 100; G.log.meals = (G.log.meals || 0) + 1; G.log.riteNote = ET.note; changeHeart(5); save(); showCredits(); }); }));
}
function showCredits() {
  const w = Rt().wish, h = Sp().hope, n = vName;
  panel = { kind: 'credits', page: 0, left: 7, pages: [['World/bg_farmmap_winter', ET.c_winter, w ? et('cw_yes', WISH[w][0]) : ET.cw_no], ['World/bg_farmmap_spring', ET.c_spring, h ? et('cs_yes', HOPES[h]) : ET.cs_no],
    ['Photos/u_boknal', ET.c_summer, ET.cu], ['Photos/a_rice', ET.c_autumn, ET.ca], ['Photos/a_grave', n('rosa'), ET.e_rosa], ['Photos/a_tteok', n('theo'), ET.e_theo], ['Photos/u_bongsunga', n('mina'), ET.e_mina],
    ['Photos/u_pancake', n('myeong'), ET.e_myeong], ['Photos/a_shower', n('mayor'), ET.e_mayor], ['Photos/u_mail', n('hangyeol'), ET.e_hangyeol], ['Photos/a_moon', ET.c_me, ET['m_' + En().reply]],
    [null, ET.c_made, ET.c_fonts.split('\n')[0]], ['Photos/e_party', ET.c_end, ET.c_end2]] };
}
function creditsNext() { if (panel.page >= panel.pages.length - 1) panel = null; else { panel.page++; panel.left = 7; sfx('page', 0.6); } }
function drawCredits() {
  ctx.fillStyle = '#0d0a0a'; ctx.fillRect(0, 0, CW, CH); ctx.imageSmoothingEnabled = false;
  const [pic, t, b] = panel.pages[panel.page], im = pic && IMG[pic];
  if (im) { const k = Math.min(816 / im.width, 516 / im.height); ctx.drawImage(im, CW / 2 - im.width * k / 2, 20 + (516 - im.height * k) / 2, im.width * k, im.height * k); }
  const y = im ? 552 : 280; drawRich(`[#ffd84a]${t}[/]`, CW / 2, y, 28, 900, 'center'); drawRich(b, CW / 2, y + 46, 19, 1100, 'center');
  drawRich(ET.c_next, CW - 130, CH - 26, 13, 260, 'center', '#c8c0b0'); hit(0, 0, CW, CH, creditsNext);
}
function homeDraws(c, draws) {
  const full = (k, z) => draws.push([z, () => sprite(c, 'World/' + k, 0, 0)]);
  if (lookingHome()) full('home_keep_gray', 99); THINGS.forEach((t, i) => { if (En().kept.includes(t)) full('home_c_' + i, 98); }); if (En().partyDone) full('home_gifts', 97);
  if (!partyNow()) return;
  draws.push([TABLE_AT[1] + 0.3, () => sprite(c, 'World/home_table', TABLE_AT[0], TABLE_AT[1], 1, 'bottom')]);
  for (const id in HOME_SEATS) { if (!villagerProgress(id).met) continue; const [x, y] = hpx(...HOME_SEATS[id]); draws.push([y > 0 ? 5 : TABLE_AT[1] + 0.2, () => sprite(c, vSit(id), x, y)]); }
}

// ------------------------------------------------------------------ spirit
function discoverSpirit() {
  const s = S().spirit; s.found = true; if (!s.forms.includes('spirit_gray')) s.forms.push('spirit_gray');
  G.spirit = { x: G.px - 0.8, y: G.py + 0.8, vx: 0, pulse: 0 };
  showAnnounce('[#8fd0ff]A little dokkaebi fire[/]\n\nDrawn by the light, a tiny gray flame bobs out of the dark and starts following you.\nGrandma Boksun would say it\'s a dokkaebi-bul. It looks hungry for color.\n\n[#ffd84a][G][/] Feed it what you\'re holding. Its flame takes the color of what it eats.', 9);
  report('spirit_found');
}
function feedSpirit() {
  const s = S().spirit; if (!s.found) return; const item = selectedItem();
  if (!item) { toast('Hold something to feed the dokkaebi fire.'); return; }
  const f = SPIRIT_FOOD[item]; if (!f) { toast(`The dokkaebi fire flickers at the ${item} and turns away.`); return; }
  const stageBefore = spiritStage(s), formBefore = spiritForm(s);
  remove(item); for (let i = 0; i < 4; i++) s.pts[i] += f[i]; s.xp += f.reduce((a, b) => a + b, 0);
  G.spirit.pulse = 1;
  toast(`The dokkaebi fire gobbles up the ${item}!`);
  const form = spiritForm(s);
  if (form !== formBefore) {
    const isNew = !s.forms.includes(form); if (isNew) s.forms.push(form);
    if (spiritStage(s) >= 1) report('spirit_young');
    toast(`[#8fd0ff]${spiritStage(s) > stageBefore ? 'The dokkaebi fire burns a little bigger!' : 'The dokkaebi fire changed color!'}[/]  ${FORM_NAMES[form]}`, 4);
    if (isNew) changeHeart(2, 'The dokkaebi fire glows with color.');
  }
}

// ------------------------------------------------------------------ villagers
// K-3: neighbours (pumasi, saecham, masil). Rules = Neighbors.cs, scenes = NeighborScenes.cs
const isEvening = h => h >= 18 && h < 22, isDay = h => h >= 6 && h < 18;
const vRestored = v => villagerProgress(v.id).wish >= v.chapters.length;
const vNext = v => vRestored(v) ? null : v.chapters[villagerProgress(v.id).wish];
const vReady = v => { const p = villagerProgress(v.id); return p.met && !vRestored(v) && G.day >= p.lastDay + 2 && !vNotYet(vNext(v)); };
const vNotYet = c => !w2On() && ((c.sn || 0) > S().season || (c.sn || 0) === S().season && (c.from || 0) > G.day - (G.story.seasonStart || 1) + 1);   // F-3b: after Chuseok, after the harvest   // F-1: chapters open by season
const vStage = v => { const n = v.chapters.length; return n ? Math.min(3, Math.round(3 * Math.min(villagerProgress(v.id).wish, n) / n)) : 0; };
const sittingOut = v => !!v.ex && isEvening(G.hour);
// F-2b: Hangyeol arrives in summer and spends evenings by the reservoir; whoever asked for help waits at the spot (moves only while off screen)
const vHere = v => villagerProgress(v.id).met || Math.max(S().season, S().highest || 0) >= (v.arrives || 0);
const vIn = v => vHere(v) && (v.es ? (isEvening(G.hour) ? v.es : isDay(G.hour) ? v.scene : null) === G.scene : v.scene === G.scene);
const MEET_THERE = ['sluice', 'freezer', 'weeds', 'orchard', 'sprout', 'sendoff', 'closed', 'schoolbell'];
const canChoreAt = (v, spot) => { const c = vNext(v), p = villagerProgress(v.id); return !!c && c.kind === 'Pumasi' && c.spot === spot && p.invited && vReady(v) && isDay(G.hour); };
const waitingAt = (v, spot) => MEET_THERE.includes(spot) && canChoreAt(v, spot);
const minaAtSteps = () => { const m = VILLAGERS.find(v => v.id === 'mina'); return vNext(m)?.kind === 'Release' && villagerProgress('mina').invited && vReady(m) && isDay(G.hour) && !sumAway('mina'); };
function updateWaiting() {
  for (const v of VILLAGERS) { const want = waitingAt(v, vNext(v)?.spot); if (want === !!v.atSpot) continue; const [x, y] = vPos(v); if (!vIn(v) || Math.hypot(G.px - x, G.py - y) > 12) v.atSpot = want; }
}
const vPos = v => sumAway(v.id) || v.atSpot ? [-999, -999] : sittingOut(v) ? (v.id === 'mayor' ? roomAnchor('hall', 'mayorSeat', [v.ex, v.ey]) : [v.ex, v.ey])
                                  : (v.id === 'rosa' ? roomAnchor('mill', 'keeper', [v.x, v.y]) : v.id === 'myeong' ? [STORE_KEEPER[0], STORE_KEEPER[1]] : [v.x, v.y]);   // F-1: Mrs. Myeongsuk at the store counter   // H-2: Grandma works inside the mill; the village head's evenings by the hall stove
function villagerSprite(v) { const st = vStage(v); return sittingOut(v) ? `Villagers/${v.id}_sit_${st}` : `Villagers/${v.id}_${st}`; }
const needsInvite = c => c.kind === 'Pumasi' || c.kind === 'Release';
function hasBubble(v) {
  const p = villagerProgress(v.id); if (!p.met) return true;
  if (sittingOut(v)) return S().masilDay !== G.day && vNext(v)?.kind === 'Masil' && vReady(v);
  const c = vNext(v); return !!c && c.kind !== 'Masil' && vReady(v) && !(needsInvite(c) && p.invited);
}
function idleLine(v) { v.idle = (v.idle || 0) + 1; const pool = vRestored(v) ? v.color : v.gray; return v.idle % 2 === 1 ? (w2On() ? WT[`i_${v.id}_${(v.idle >> 1) % 2}`] : v.season[S().season]) : pool[v.idle % pool.length]; }
function invite(v, c) {
  const p = villagerProgress(v.id), lines = [c.invite];
  if (needsInvite(c)) p.invited = true;
  if (c.kind === 'Fish' && !has('Fishing Rod')) { add('Fishing Rod'); unlock('fishing'); lines.push('[#9dff9d]Received:[/] Fishing Rod'); }
  if (c.kind === 'Saecham' && c.need && !has(c.need)) lines.push(`[#c8c0b0](Hold a ${c.need} and talk to them.)[/]`);
  if (c.kind === 'Acorn' && !has('Acorn')) { add('Acorn', 2); lines.push('[#9dff9d]Received:[/] Acorn x2'); }   // F-1
  lines[lines.length - 1] += `\n[#c8c0b0]${c.hint}[/]`;
  return lines;
}
function talk(v) {
  G.log.talked = (G.log.talked || 0) + 1;
  const p = villagerProgress(v.id), portrait = villagerSprite(v), c = vNext(v);
  if (!p.met) { p.met = true; p.lastDay = -99; report('villager_met', v.id); say(v.name, [v.intro, ...(c && c.kind !== 'Letter' && !vNotYet(c) ? invite(v, c) : [])], portrait); return; }
  if (Sp().samjitDone && Sp().hwajeonTo === v.id && !Sp().hwajeonThanked) { Sp().hwajeonThanked = true; say(v.name, [THANKS_LINE[v.id]], portrait); changeHeart(1); return; }   // F-1
  if (bringTteok(v)) return;   // F-3c
  if (v.id === 'rosa' && S().sikhyeDay !== G.day && G.thirst < 60) {   // W-1: Grandma's sikhye, once a day when you're thirsty
    S().sikhyeDay = G.day;
    say(v.name, ['You look parched. Here, have a bowl of sikhye before you go. I made it this morning.', '(Sweet, cold rice punch with rice grains floating on top. It goes down in one breath.)'], portrait,
      () => { sfx('gulp', 0.8); G.thirst = Math.min(100, G.thirst + 45); G.hunger = Math.min(100, G.hunger + 5); G.log.drank = true; changeHeart(1, 'Grandma Boksun gave you a bowl of sikhye.'); });
    return;
  }
  if (sittingOut(v)) {
    if (S().masilDay !== G.day) ask(v.name, `Sit with ${v.name} for a while? (masil: one house a night)`, portrait, () => masil(v), () => say(v.name, [idleLine(v)], portrait), 'Sit down', 'Just say hi');
    else say(v.name, ['Already been visiting tonight? Go get some sleep.'], portrait);
    return;
  }
  const held = selectedItem(), food = !!held && ITEMS[held]?.cat === 'Food' && has(held), day = isDay(G.hour);
  if (c && c.kind === 'Saecham' && vReady(v) && day && food && (!c.need || c.need === held)) {
    ask(v.name, `${c.invite}\n[#ffd84a]Share your ${held} as a work-break meal?[/]`, portrait, () => saecham(v, held, true), null, 'Eat together', 'Not now'); return;
  }
  if (c && vReady(v) && c.kind !== 'Masil') {
    if (c.kind === 'Letter') { say(v.name, [c.invite], portrait, () => letter(v)); return; }
    v.idle = (v.idle || 0) + 1;
    if (!(needsInvite(c) && p.invited) || v.idle % 2 === 0) { say(v.name, invite(v, c), portrait); return; }
  }
  if (food && day && p.saechamDay !== G.day) { ask(v.name, `${idleLine(v)}\n[#ffd84a]Share your ${held}?[/]`, portrait, () => saecham(v, held, false), null, 'Eat together', 'Not now'); return; }
  if (v.id === 'myeong' && day && roomAt(G.px, G.py)) { openShop(); return; }   // F-1: nothing to say? the shop
  const lines = [idleLine(v)]; if (c && c.kind === 'Masil' && vReady(v)) lines.push(c.invite);
  say(v.name, lines, portrait);
}
function finishChapter(v, done, before) {
  const p = villagerProgress(v.id), c = vNext(v);
  p.wish++; p.lastDay = G.day; if (c.unlock === 'closed_sign') p.lastDay = planClosed() - 1;   // F-3b
  p.invited = false; p.chore = 0; v.pulse = 1;
  addKindness(3); report('wish'); const restored = vRestored(v); if (restored) report('restored');
  const rw = []; if (c.gold) { addGold(c.gold); rw.push(c.gold + 'G'); }
  (c.reward || []).forEach(([n, k]) => { add(n, k); rw.push(`${n} x${k}`); });
  if (c.unlock && unlock(c.unlock) && c.unlockText) rw.push(c.unlockText);
  const lines = [...(before || []), ...c.scene]; if (rw.length) lines.push('[#9dff9d]Received:[/] ' + rw.join(', '));
  if (c.favor && unlock(c.favor) && c.favorText) lines.push('[#ffd84a]Pumasi returned:[/] ' + c.favorText);
  if (restored) lines.push(v.restored);
  if (c.heart) changeHeart(c.heart, `${v.name} smiled.`);
  say(v.name, lines, villagerSprite(v), () => {
    if (restored) { showAnnounce(`[#ffd84a]${v.name}'s colors have returned![/]\n\n${VILLAGERS.filter(vRestored).length} / ${VILLAGERS.length} neighbors`, 4); changeHeart(5, 'The village feels a little brighter.'); }
    if (done) done();
  });
}
function saecham(v, food, chapter) {
  if (!has(food)) return; remove(food, 1); villagerProgress(v.id).saechamDay = G.day; G.log.saecham = true; S().saechamCount = (S().saechamCount || 0) + 1;
  if (chapter) { finishChapter(v); return; }
  addKindness(1); changeHeart(2, 'You shared a work-break meal.');
  say(v.name, [`(You sit down together and share the ${food}.)`, 'Food tastes better when someone brings it. Thank you.'], villagerSprite(v));
}
function masil(v) {
  S().masilDay = G.day; G.log.masil = true; S().masilCount = (S().masilCount || 0) + 1;
  const stood = [G.px, G.py]; const seat = vPos(v); G.px = seat[0] + 0.72; G.py = seat[1]; G.sitting = true;
  const standUp = () => { G.sitting = false; [G.px, G.py] = stood; G.hour = Math.min(G.hour + 1, 23); };
  if (vNext(v)?.kind === 'Masil' && vReady(v)) { finishChapter(v, standUp); return; }
  changeHeart(1, 'A quiet evening with a neighbor.');
  say(v.name, ['(You sit side by side for a while.)', v.masil[G.day % v.masil.length]], villagerSprite(v), standUp);
}
function letter(v) {
  const face = villagerSprite(v);
  const write = (first, last) => { showAnnounce(`[#ffd84a]A letter[/]\n\n${first}\nI lit the forge again. A neighbor worked the bellows for me. I remembered what you used to say, that it sings.\n${last}`, 9); finishChapter(v); };
  const second = first => ask(v.name, '...And how should it end?', face, () => write(first, '"I miss you."'), () => write(first, '"Come anytime. I\'ll keep the fire going."'), 'I miss you', 'Come anytime');
  ask(v.name, 'How should it start? You write, I\'ll talk.', face, () => second('"How are you doing? It\'s Dad."'), () => second('"I\'m sorry. It\'s Dad."'), 'How are you?', "I'm sorry.");
}
function onFishCaught() { const m = VILLAGERS.find(v => v.id === 'mina'); if (m && villagerProgress('mina').met && vNext(m)?.kind === 'Fish') finishChapter(m); }
const CHORES = [{ id: 'steamer', who: 'rosa', scene: 'market', x: roomAnchor('mill', 'steamer', [-7.8, 0.95])[0], y: roomAnchor('mill', 'steamer', [-7.8, 0.95])[1] }, { id: 'forge', who: 'theo', scene: 'market', x: 1.15, y: 0.85 },
                { id: 'briquettes', who: 'mayor', scene: 'market', x: 4.35, y: -3.35 }, { id: 'sled', who: 'mina', scene: 'farm', x: -6.0, y: -3.55 },
                // F-2b: only there while their chapter is open; f = where the neighbour waits
                { id: 'sluice', who: 'theo', scene: 'lake', x: 264.0, y: -6.05, summer: true, f: [1.15, -0.1] }, { id: 'freezer', who: 'myeong', scene: 'market', x: 13.65, y: 1.6, summer: true, f: [0.8, 0.05] },
                { id: 'weeds', who: 'mayor', scene: 'market', x: 26.9, y: -0.95, summer: true, f: [-1.7, 0.3] }, { id: 'postbike', who: 'hangyeol', scene: 'market', x: 1.7, y: -6.75, summer: true },
                // F-3b: keep = what you did together stays there after this unlock; g = visitors
                { id: 'orchard', who: 'rosa', scene: 'sunset', x: 322.5, y: 1.6, summer: true, f: [1.4, 0.1], keep: 'orchard_bench' }, { id: 'millwheel', who: 'rosa', scene: 'market', x: roomAnchor('mill', 'millwheel', [42, 1.6])[0], y: roomAnchor('mill', 'millwheel', [42, 1.6])[1], summer: true, keep: 'mill_running' },
                { id: 'sprout', who: 'mina', scene: 'forest', x: 201.9, y: -0.9, summer: true, f: [1.15, 0.1], keep: 'mina_sprout' }, { id: 'sendoff', who: 'mina', scene: 'market', x: -4.2, y: -7.3, summer: true, f: [1.1, -0.05], g: [[-1.15, 0.05], [-1.9, 0]] },
                { id: 'closed', who: 'myeong', scene: 'market', x: 7.4, y: 0.35, summer: true, f: [1.0, 0.1] }, { id: 'schoolbell', who: 'mayor', scene: 'market', x: 25.0, y: -4.7, summer: true, f: [-1.3, 0], keep: 'bell_up' },
                { id: 'sign', who: 'theo', scene: 'market', x: -3.35, y: 1.75, summer: true, keep: 'forge_sign' }];
CHORES.find(c => c.id === 'forge').g = [[-1.15, 0.05]];
const FOLK = ['orchard', 'millwheel', 'sprout', 'sendoff', 'closed', 'schoolbell', 'sign'], SHOP_DOOR = [7.51, 2.45];
const KEPT_LINE = { orchard: "A bench for two. There's a cushion on his side now, for whoever comes.", millwheel: 'New rice cake, laid out to dry. The machine is still a little warm.', sprout: "Two leaves above a blanket of leaves. Shh. It's asleep.",
  schoolbell: 'Daeng... Out in the fields, somebody straightens up and waves.', sign: 'A hammer, a flame, two little notes. "Dongsu\'s Forge. Still singing."' };
const riteOn = d => [4, 6, 7, 10, 12, 19, 20].includes(sumDay(d));
function planClosed() { let d = G.day + 1; while (riteOn(d)) d++; return Au().closedDay = d; }
const shopClosed = () => Au().closedDay === G.day;
function openShop() { if (shopClosed()) toast('"Closed today." The shelves are tidy and the fridge hums to itself. Come back tomorrow.', 3.5); else panel = { kind: 'shop', tab: 'buy' }; }
const kept = s => !!s.keep && unlocked(s.keep);
function folkSpot() {   // the autumn places take [E] before anything else nearby
  const s = CHORES.find(s => FOLK.includes(s.id) && s.scene === G.scene && (choreOpen(s) || kept(s)) && near(s.x, s.y + 0.3, 1.4)); if (!s || VILLAGERS.some(v => vIn(v) && near(...vPos(v), 1.0))) return null;
  const v = VILLAGERS.find(x => x.id === s.who);
  if (choreOpen(s)) return [canChoreAt(v, s.id) ? `[E] Help out (${villagerProgress(v.id).chore}/3)` : '[E] Look', () => useChore(s)];
  return [s.id === 'schoolbell' ? '[E] Ring the bell' : '[E] Look', () => { if (s.id === 'schoolbell') sfx('school_bell', 0.8); toast(KEPT_LINE[s.id], 3.5); }];
}
const choreOpen = s => { if (!s.summer) return true; const v = VILLAGERS.find(x => x.id === s.who); return s.id === 'postbike' ? vIn(v) && !sumAway(v.id) : vNext(v)?.spot === s.id && vReady(v); };
const choreNear = () => CHORES.find(s => s.scene === G.scene && choreOpen(s) && near(s.x, s.y + 0.3, 1.4));
function useChore(s) {
  const v = VILLAGERS.find(x => x.id === s.who), p = villagerProgress(v.id), c = vNext(v);
  const mine = c && c.kind === 'Pumasi' && c.spot === s.id;
  if (!mine || !p.invited || !vReady(v) || !isDay(G.hour)) {
    if (s.id === 'steamer' && canSteam()) { steamTteok(); return; }   // F-3c
    toast(mine && !p.invited ? `Talk to ${v.name} first.` : mine && !isDay(G.hour) ? "It's too late for that today." : { steamer: `${v.name}'s rice-cake steamer.`, forge: `${v.name}'s forge and bellows.`, briquettes: 'Coal briquettes for the village hall.', sled: "Mina's wooden ice sled.",
      sluice: "The reservoir's sluice wheel, rusted stiff.", freezer: "The stationery shop's old freezer.", weeds: "Weeds up to your waist. There's a road under there.", postbike: "The mail carrier's red motorbike. The helmet has a sunflower sticker.",
      orchard: 'Vines, and something wooden under them.', millwheel: 'New rice, soaking. The green machine is waiting.', sprout: 'A tiny oak in a ring of pebbles.', sendoff: 'Bags by the bus stop.', closed: 'A stool, a sheet of paper, a brush.', schoolbell: 'Two posts, and the old school bell waiting on the ground.' }[s.id], 2.5); return;
  }
  if (sumAway(v.id)) { toast(`${v.name} is with everyone else right now. Later.`, 2.5); return; }   // F-3b
  if (!useEnergy(3)) return;
  p.chore++; doAction(['sled', 'weeds', 'postbike', 'sprout', 'sendoff', 'closed'].includes(s.id) ? 'harvest' : 'hoe', s.x, s.y); burst('dust', s.x, s.y);
  toast(`${c.steps[p.chore - 1]}  (${p.chore}/${c.steps.length})`, 2.5);
  if (p.chore >= c.steps.length) { G.log.pumasi = true; if (s.id === 'sluice') clearLake(0, 10); if (s.id === 'schoolbell') sfx('school_bell', 0.8); finishChapter(v); }
}
const helpWanted = () => { const v = VILLAGERS.find(v => vNext(v)?.kind === 'Pumasi' && vReady(v)); return v ? vNext(v).spot + (vNext(v).sn === 3 && ['forge', 'postbike'].includes(vNext(v).spot) ? '_autumn' : '') : null; };

// ------------------------------------------------------------------ K-4: the winter solstice and Jeongwol Daeboreum (RiteState.cs, RiteScenes.cs)
function Rt() { const r = G.story.rites || (G.story.rites = {}); return Object.assign(r, Object.assign({ dongjiPrep: 0, dongjiMemory: null, dongjiPot: false, dongjiDelivered: [], dongjiDone: false,
  boreumDay: -1, daljipWood: 0, bureom: false, jwibul: false, lit: false, burned: null, wish: null, boreumDone: false }, r)); }
const RITE = { dongji: 7, prepFrom: 5, steps: 3, bowls: 5, earliest: 12, notice: 2, scheduleFrom: 9 };
const POT_AT = roomAnchor('mill', 'pot', [-7.6, -0.55]), GATE_AT = [2.0, -2.55], DALJIP = ANCHOR('daljip', 18.5, -9.4);
const woodNeed = () => unlocked('favor_hands') ? 3 : 5;
const boreumSched = () => !w2On() && Rt().boreumDay >= 0 && !Rt().boreumDone;
const daljipBuilt = () => Rt().daljipWood >= woodNeed();
const boreumNight = () => boreumSched() && G.day >= Rt().boreumDay && G.hour >= 19;
const gathering = () => boreumNight() && daljipBuilt();
const byTheFire = () => { const r = Rt(); return r.boreumDone && !w2On() && S().season === 0 && G.day === r.boreumDay && G.hour >= 19; };
const dongjiWindow = () => !w2On() && S().season === 0 && G.day >= RITE.prepFrom && G.day <= RITE.dongji;
const canDeliver = who => !w2On() && G.day === RITE.dongji && Rt().dongjiPot && !Rt().dongjiDone && !Rt().dongjiDelivered.includes(who);
const MEMORY = { dinner: ['Convenience-store dinners, eaten alone', 'Rolling rice balls, I remembered all those dinners eaten alone. Tonight I ate with someone.'],
  train: ['The last train home', "Rolling rice balls, I remembered the last train home. I won't need to run for it anymore."],
  office: ['Office lights that never went off', 'Rolling rice balls, I remembered the office lights that never went off. Here, the lights go out at night.'] };
const BURN = { badge: ['My company ID badge', 'The badge that hung around my neck curls up in the fire. My neck feels lighter.'],
  overtime: ['My overtime log', 'Page after page of late nights goes up in sparks. Every one of those hours was mine.'],
  mail: ['A printout of unread emails', 'Three hundred unread emails, and none of them can reach me here.'] };
const WISH = { sleep: ['I want to sleep well', 'Just like I wrote on my wish paper, I slept well.'], laugh: ['I want to laugh with someone', 'Just like I wrote on my wish paper, I laughed with someone.'],
  eat: ['I want to eat slowly', 'Just like I wrote on my wish paper, I ate slowly.'], rest: ["It's okay to do nothing", 'Just like I wrote on my wish paper, I did nothing for a while. It was fine.'] };
const DONGJI_LINE = { rosa: "Me too? Ha, first time in years someone's served me a bowl. ...It's sweet.", theo: "Red beans keep the bad stuff away, they say. ...Thanks. I'll eat it while it's hot.",
  mina: "Grandma says I have to eat as many rice balls as I am old! ...That's nine. I can do it.", mayor: 'Ah, patjuk on the winter solstice! Now it really feels like the village is alive.' };
const vName = id => VILLAGERS.find(v => v.id === id).name, vFace = id => `Villagers/${id}_${vStage(VILLAGERS.find(v => v.id === id))}`;
const wishKept = (w, f) => w === 'sleep' ? f.onTime && !f.passedOut : w === 'laugh' ? !!f.masil : w === 'eat' ? f.meals >= 1 : w === 'rest' ? !!f.rested : false;
function choose(title, options, pick) { panel = { kind: 'choice', title, options, pick }; }
function riteBroadcast(day) {
  if (w2On()) return w2Broadcast(day);
  const r = Rt();
  if (!r.dongjiDone && day === RITE.prepFrom) return 'The winter solstice is the day after tomorrow. Grandma Boksun is making red bean porridge at the mill. Lend a hand sorting beans, eh?';
  if (!r.dongjiDone && day === RITE.dongji) return "Today is the winter solstice. Share a bowl of red bean porridge, and don't forget to scatter beans at your gate.";
  if (!boreumSched()) return null;
  const left = r.boreumDay - day;
  if (left === 2) return 'The first full moon, Jeongwol Daeboreum, is in two days! Bring wood to the empty paddy south of the new house for the moon-house bonfire.';
  if (left === 1) return 'Tomorrow is Daeboreum. Anyone helping stack the moon house, head down to the paddy.';
  if (left === 0) return 'Today is Jeongwol Daeboreum! Crack your nuts this morning, and at seven tonight we light the moon house in the paddy!';
  return left < 0 ? 'The moon house is still standing. Come down to the paddy this evening, even if it\'s a day late.' : null;
}
function riteTalk(v) {
  if (w2On()) return w2Talk(v);   // F-4b
  const r = Rt();
  if (v.id === 'rosa' && G.day === RITE.dongji && r.dongjiPrep >= RITE.steps && !r.dongjiPot && !r.dongjiDone) { takePot(); return true; }
  if (canDeliver(v.id) && has('Red Bean Porridge')) {
    remove('Red Bean Porridge', 1); r.dongjiDelivered.push(v.id); r.dongjiDone = r.dongjiDelivered.length >= RITE.bowls;
    say(v.name, [DONGJI_LINE[v.id]], villagerSprite(v), r.dongjiDone ? finishDongji : null); return true;
  }
  if (v.id === 'mina' && boreumSched() && G.day >= r.boreumDay && G.hour >= 6 && G.hour < 18 && !r.bureom) {
    say(v.name, ['Grandma says to bite these. Walnuts and peanuts. They\'re called bureom.',
      "If you crack something hard with your teeth on the morning of Daeboreum, you won't get boils all year. ...I don't know what boils are either.",
      'On three, together! One, two, three... *crack!*'], villagerSprite(v), () => { r.bureom = true; sfx('bureom_crack'); changeHeart(1, 'Crack! No boils this year.'); G.log.riteNote = 'Mina and I cracked walnuts with our teeth this morning. Hers went flying.'; });
    return true;
  }
  return false;
}
function takePot() {
  Rt().dongjiPot = true; add('Red Bean Porridge', RITE.bowls);
  say(vName('rosa'), ['Five bowls. One for each house: the Dongsu place, little Mina, the village head... and me, of course.', 'And the last one, scatter it at your own gate. Red beans keep the bad things out.'], vFace('rosa'));
}
function finishDongji() {
  G.log.riteNote = "On the solstice I carried porridge from house to house. The longest night, and I wasn't cold.";
  changeHeart(4, 'Every house got a bowl of porridge.'); requestWave(false);
  showAnnounce('[#ffd84a]Winter solstice[/]\n\nThe longest night of the year.\nFrom tomorrow, the days grow longer again.', 6);
}
function useRitePot() {
  const r = Rt();
  if (dongjiWindow() && G.hour >= 6 && G.hour < 20 && r.dongjiPrep < RITE.steps && !r.dongjiDone) {
    if (!useEnergy(2)) return; r.dongjiPrep++; doAction('harvest', POT_AT[0], POT_AT[1]); burst('dust', POT_AT[0], POT_AT[1]);
    toast(['You sort the red beans, picking out the little stones.', 'You press the boiled beans through a sieve. The kitchen smells sweet.', 'You roll little rice-flour balls (saealsim) between your palms.'][r.dongjiPrep - 1] + `  (${r.dongjiPrep}/${RITE.steps})`, 2.5);
    if (r.dongjiPrep >= RITE.steps) choose('Rolling rice balls, something from the city comes back to you...', Object.values(MEMORY).map(m => m[0]), i => {
      const id = Object.keys(MEMORY)[i]; r.dongjiMemory = id; G.log.riteNote = MEMORY[id][1];
      say(vName('rosa'), ["You've gone quiet. ...You don't have to say. Rice balls are for rolling things up and letting them go.", 'Come back on the solstice. I\'ll ladle you out the porridge.'], vFace('rosa'));
    });
    return;
  }
  if (G.day === RITE.dongji && r.dongjiPrep >= RITE.steps && !r.dongjiPot && !r.dongjiDone) { takePot(); return; }
  toast(r.dongjiPrep >= RITE.steps && !r.dongjiPot ? 'The porridge will be ready on the solstice (day 7).' : 'A big pot of red bean porridge, bubbling.', 2.5);
}
function useGate() {
  const r = Rt(); if (!canDeliver('gate') || !has('Red Bean Porridge')) return false;
  remove('Red Bean Porridge', 1); r.dongjiDelivered.push('gate'); r.dongjiDone = r.dongjiDelivered.length >= RITE.bowls; doAction('water', GATE_AT[0], GATE_AT[1]);
  toast('You scatter red beans at the gate. Bad memories stop here.', 3); if (r.dongjiDone) finishDongji(); return true;
}
function useDaljip() {
  const r = Rt();
  if (boreumSched() && G.day >= r.boreumDay - RITE.notice && !daljipBuilt()) {
    const have = G.inv.Wood || 0; if (!have) { toast(`The moon house needs wood. (${r.daljipWood}/${woodNeed()})`, 3); return; }
    const n = Math.min(have, woodNeed() - r.daljipWood); r.daljipWood += n; remove('Wood', n); doAction('harvest', DALJIP[0], DALJIP[1]); burst('dust', DALJIP[0], DALJIP[1]);
    if (!daljipBuilt()) { toast(`You stack the wood. (${r.daljipWood}/${woodNeed()})`, 2.5); return; }
    G.log.pumasi = true;
    say(vName('mayor'), [...(unlocked('favor_hands') ? ['See? One announcement and the whole village came out. Pumasi pays back.'] : []),
      "Grandma Boksun brought straw, Dongsu brought pine branches, and Mina tied the rope. It's a fine moon house.", `Seven o'clock on Daeboreum night (day ${r.boreumDay}). Don't be late.`], vFace('mayor'));
    return;
  }
  if (daljipBuilt() && boreumNight()) { ceremony(); return; }
  if (daljipBuilt() && boreumSched()) { toast(G.day < r.boreumDay ? `The moon house is ready. Daeboreum is day ${r.boreumDay}, at seven in the evening.` : 'Come back at seven this evening.', 3); return; }
  if (r.boreumDone) toast('Where the moon house burned. The ashes are still warm.', 2.5);
}
let jwibul = null;
function ceremony() {
  const r = Rt();
  if (!r.jwibul) { say(vName('mina'), ['I put embers in the can! Swing it round and round, like this!', '(Hold the wire and swing. A ring of fire spins in the dark.)'], vFace('mina'), () => { jwibul = { t: 0, done: () => { r.jwibul = true; moonrise(); } }; }); return; }
  moonrise();
}
function moonrise() {
  say(vName('mayor'), ["There! The moon's up! Light it, light it!", 'Everyone, make a wish when the flames go up.'], vFace('mayor'), () => {
    Rt().lit = true; sfx('fire_whoosh');
    panel = { kind: 'view', layers: ['rite_moon'], caption: '[#ffd84a]The first full moon of the year[/]   The moon house burns, and the village stands around it.', onClose: burnChoice };
  });
}
function burnChoice() {
  choose('You brought something from the city. What goes into the fire?', Object.values(BURN).map(b => b[0]), i => {
    const id = Object.keys(BURN)[i]; Rt().burned = id; say('Me', [BURN[id][1]], null, wishChoice);
  });
}
function wishChoice() {
  choose('A wish paper. One wish, just for you.', Object.values(WISH).map(w => w[0]), i => {
    const r = Rt(); r.wish = Object.keys(WISH)[i]; r.lit = true; r.boreumDone = true;
    G.log.riteNote = `I put ${BURN[r.burned][0][0].toLowerCase() + BURN[r.burned][0].slice(1)} in the moon house fire, and wrote "${WISH[r.wish][0]}" on a wish paper.`;
    say(vName('rosa'), [`Tied your wish on? "${WISH[r.wish][0]}"... good. The fire will carry it up.`], vFace('rosa'),
      () => say(vName('mayor'), ["Well then. Spring will be here tomorrow morning. You'll see."], vFace('mayor'), () => { changeHeart(6, 'The village greeted the first full moon together.'); requestWave(true); }));
  });
}
function riteNear() {
  if (w2On()) return null;
  if (G.scene === 'market' && dongjiWindow() && !Rt().dongjiDone && near(POT_AT[0], POT_AT[1] + 0.3, 1.5)) return 'pot';
  if (G.scene === 'farm' && canDeliver('gate') && has('Red Bean Porridge') && near(GATE_AT[0], GATE_AT[1] + 0.3, 1.5)) return 'gate';
  if (G.scene === 'farm' && (boreumSched() && G.day >= Rt().boreumDay - RITE.notice || Rt().boreumDone && S().season === 0 && !w2On()) && near(DALJIP[0], DALJIP[1] - 0.2, 1.6)) return 'daljip';
  return null;
}
function ritePrompt() {
  { const k = w2Near(); if (k) return w2Hint(k); }
  const n = riteNear(), r = Rt(); if (!n) return null;
  if (n === 'pot') return r.dongjiPrep < RITE.steps ? `[E] Help with the porridge (${r.dongjiPrep}/${RITE.steps})` : G.day === RITE.dongji && !r.dongjiPot ? '[E] Take the porridge' : 'Red bean porridge pot';
  if (n === 'gate') return '[E] Scatter red beans at the gate';
  if (!daljipBuilt() && boreumSched()) return `[E] Stack wood on the moon house (${r.daljipWood}/${woodNeed()})`;
  return boreumNight() ? '[#ffd84a][E] Join the Daeboreum rite[/]' : 'The moon house';
}

// ------------------------------------------------------------------ K-5: the demo ending (DemoEnd.cs, DemoRecap.cs)
let demoEndPending = false;
const STORE = { url: 'https://itch.io/', name: 'itch.io' };
function demoRecap() {
  const r = Rt(), j = Jg(), L = [`You lived in the village for ${G.day - 1} days.`];
  if (r.dongjiMemory) L.push(`On the solstice, rolling rice balls, you remembered "${MEMORY[r.dongjiMemory][0]}".`);
  if (r.burned) { const b = BURN[r.burned][0]; L.push(`You let the moon house fire take ${b.startsWith('My ') ? 'your ' + b.slice(3) : b[0].toLowerCase() + b.slice(1)}.`); }
  if (r.wish) L.push(`Your wish paper said: "${WISH[r.wish][0]}".`);
  const restored = VILLAGERS.filter(vRestored).map(v => v.name), close = VILLAGERS.filter(v => !vRestored(v) && villagerProgress(v.id).wish > 0).length;
  if (restored.length) L.push(`Color came back to ${restored.join(', ')}.`);
  if (close) L.push(`You grew closer to ${close} more neighbor(s). Their stories go on in spring.`);
  if ((j.madeD || 0) + (j.madeG || 0)) L.push(`You made your own sauces: ${j.madeD || 0} doenjang, ${j.madeG || 0} ganjang.`); else if (j.jars.some(x => x.start >= 0)) L.push('Sauce is still ripening in your jars.');
  if (S().saechamCount || S().masilCount) L.push(`You shared ${S().saechamCount || 0} work-break meal(s) and spent ${S().masilCount || 0} evening(s) visiting.`);
  return L;
}
function drawDemoEnd() {
  ctx.fillStyle = '#0d0a0a'; ctx.fillRect(0, 0, CW, CH); ctx.imageSmoothingEnabled = false;
  const pg = panel.page, pic = pg === 0 ? 'World/bg_farmmap_spring' : pg === 2 ? 'World/bg_lake_summer' : null;
  if (pic && IMG[pic]) ctx.drawImage(IMG[pic], CW / 2 - 400, 16, 800, 444);
  box(CW / 2 - 470, pic ? 470 : 140, 940, pic ? 190 : 420);
  const ty = pic ? 486 : 170;
  const T = ['Spring has come', 'Me, this winter', 'The rest of the year, in the full game', 'Thank you for playing the demo'][pg];
  const B = [ "The snow on the ridges melts. The stream runs again.\nThe village you came to with a gray heart is green this morning.", demoRecap().join('\n'),
    '· Spring: flower pancakes on Samjinnal, the back hill wakes up\n· Summer: washing your hair in iris water on Dano, the reservoir\n· Autumn: the Chuseok full moon, Sunset Hill, kimchi-making with the whole village\n· Every neighbor\'s spring, summer and autumn stories',
    `If you'd like to see the rest of the year, follow the game on ${STORE.name}.\nIt helps a small developer more than you know.\n\n[#ffd84a][1][/] Follow on ${STORE.name}     [#ffd84a][2][/] Back to title` ][pg];
  drawRich(`[#ffd84a]${T}[/]`, CW / 2, ty, 26, 900, 'center');
  drawRich(B, CW / 2, ty + 44, 17, 880, 'center');
  drawRich(pg < 3 ? '[E] / Space / click: next' : '[1] or [2]', CW / 2, CH - 30, 14, 600, 'center', '#c8c0b0');
  hit(0, 0, CW, CH, () => { if (panel.page < 3) panel.page++; });
}

// ------------------------------------------------------------------ F-4b: the second winter (SecondWinter.cs, SecondWinterScenes.cs)
const WT = {
  title: "Winter again",
  arrive: "Snow fell in the night. The first of the year.\nThe colors stayed. Even under the snow, you know which roof is whose.",
  chilies: "You brought the last chilies in before the snow. {0} gochugaru.",
  next_due: "Winter comes back on day {0}",
  next_dongji: "The winter solstice is day {0}. This year, in your yard",
  next_moon: "Jeongwol Daeboreum is day {0}",
  next_wait: "The moon house is waiting. Any evening will do",
  next_done: "The second winter",
  b_due: "It'll be cold tonight. Bring in whatever's still in the field. My knee says snow. The first snow.",
  b_snow: "First snow! Whoever's on the snow-shoveling list, you know who you are.",
  b_prep: "The solstice is the day after tomorrow. This year's porridge is being made in the yard with the big jars. I'm told the owner of the yard finds out from this broadcast.",
  b_dongji: "Solstice today! Red bean porridge from four o'clock, in the yard with the big jars. Bring your own spoon.",
  b_build: "Daeboreum is in two days. The moon house needs wood, and this year it needs a boss. I've talked it over with my back. It won't be me.",
  b_moon: "Jeongwol Daeboreum! Crack your nuts, and come to the paddy at seven. We light it when our new boss says so.",
  b_moon_late: "The moon house is still standing. There's still plenty of moon left. Any evening.",
  h_snow: "Mina is jumping up and down in the lane. [E] Go to her",
  h_roll: "[E] Roll the snow",
  s_mina: "FIRST SNOW! It came! Your nails! Show me your nails!",
  s_nail: "(You take off your glove. At the very tip of your little finger there's one line of red left, thin as a thread.)",
  s_left: "It's still there! It counts! It totally counts! What did you wish for? You can say it now!",
  w_someone: "(\"Let me see someone I miss.\" You look up. Grandma Boksun is coming down the lane with a broom. Behind her the village head. Behind him, Mr. Dongsu. You'd been missing them since yesterday evening.)",
  w_sleep: "(\"Let me sleep well at night.\" Come to think of it, you never heard the snow last night. You were asleep.)",
  w_stay: "(\"Let me still be here next summer.\" It isn't summer yet. But Mina is already stamping out a square in the snow. \"The balsam goes HERE next year.\")",
  s_plain: "Look! Mine! There's THIS much left! ...Oh. You didn't do yours. That's okay. You can have half of mine.",
  s_half: "(She presses her little finger against yours, hard. \"That's how it moves over. Grandma said so. No, I said so.\" A snowflake lands on both fingers at once and melts before you can think of a wish.)",
  s_go: "Okay! Snowman! You do the bottom. I'm the head department.",
  roll1: "You push. It's the size of a cabbage, then a jar, then it won't go any further.",
  roll2: "Mina's head is perfectly round. It takes both of you to lift it.",
  roll3: "A gourd for a hat, a chili for a nose. She borrowed them. She'll tell her later.",
  s_name: "(You both step back.) It's facing the bus stop! That's so if somebody gets off, somebody's already waiting.",
  s_heart: "Somebody's standing guard over the lane.",
  s_diary: "First snow. Mina and I made a snowman. It's looking toward the bus stop.",
  s_missed: "There's a snowman in the lane. A note is stuck on its twig: \"I did it by myself but I left your half of the face for you. Never mind. I did that too. - Mina\"",
  s_look: "The snowman is looking toward the bus stop. The snow on its shoulders is new every morning.",
  h_pot0: "The big pot has moved into your yard. [E] Sort the red beans",
  h_pot1: "[E] Press the beans through the sieve",
  h_pot2: "[E] Roll the rice balls",
  h_ready: "The porridge will be ready on the solstice, from four o'clock (day {0})",
  h_serve: "Everyone's here, each holding a spoon. [E] Ladle it out",
  p1: "I'm not doing it. I'm only looking. ...There's a stone. There. No, there. All right, I'm not looking.",
  p2: "Sieve's got a hole. (He mends it with a bit of wire, right there, standing up.) ...Go on.",
  p3: "Wash your hands! That's what you're supposed to say! You're the grandma this year!",
  m_ask: "You roll the dough between your palms. Something comes back to you...",
  m_ask_last: "Last year it was \"{0}\". This year, something else comes back...",
  m_rain: "Rain, and somebody frying something",
  m_bench: "A bench with no room left on it",
  m_song: "A planting song you only half know",
  d_rain: "Rolling rice balls, I thought of rain, and somebody frying something. The city didn't come up at all.",
  d_bench: "Rolling rice balls, I thought of a bench with no room left on it. The city didn't come up at all.",
  d_song: "Rolling rice balls, I hummed the half of the planting song that I know. Mina knew the other half.",
  m_after: "You're smiling. You weren't, last time. (Grandma Boksun lines the rice balls up on the tray, biggest to smallest.) Four o'clock on the solstice. Don't you dare be nervous.",
  v_help: "(The beans are half done and it's nearly four. Nobody says anything. Six people roll up their sleeves, and it's ready.)",
  v_mayor: "Served by somebody younger than me, in a yard that was empty two winters ago. Give me a minute. It's the steam.",
  v_theo: "...Not too sweet. Good. (He holds out the empty bowl. He has never once asked for seconds.)",
  v_mina: "Ten rice balls! I'm ten now! I counted. You gave me eleven. I'm not telling anyone.",
  v_myeong: "I closed the shop. Two o'clock! On a weekday! The sign says \"Gone for porridge\". No, I'm not sorry.",
  v_hangyeol: "This was on my route today. \"One bowl, eat while hot.\" It didn't have a stamp, but I delivered it. To me.",
  v_rosa: "(She eats all of it without a word. Then she looks into the bowl.) ...I've ladled this out for fifty years, and I never knew it was this warm on this side.",
  v_extra: "(There's one bowl more than there are people.) Leave it on the bench. You always make one more. That's not a mistake. That's for whoever comes.",
  v_title: "Winter solstice",
  v_card: "The longest night of the year.\nLast year you carried the bowls. This year they came to you.",
  v_heart: "Seven bowls, and one more.",
  v_diary: "I made the solstice porridge in my own yard. Seven bowls and one more. I left the last one on the bench.",
  v_missed: "The solstice went by. They made the porridge in your yard and kept their voices down so you could rest. One bowl is still warm on the step.",
  bowl_full: "One extra bowl, with a spoon. For whoever comes.",
  bowl_morning: "The bowl on the bench is empty. Washed, even, and turned upside down. Nobody knows who.",
  bowl_empty: "The bowl, washed and turned over. There are footprints in the snow, but only going away.",
  h_build: "[E] Stack wood on the moon house ({0})",
  no_wood: "The moon house needs wood. ({0})",
  stack: "You stack the wood. ({0})",
  built1: "Straw's here! Pine's here! Rope's here! ...What are you all looking at me for? Look at the boss.",
  built2: "(Everyone looks at you. You point at the leaning side. Three people go and hold it up.) See? That's all being a boss is.",
  h_wait: "The moon house is ready. Daeboreum: day {0}, from 7 PM",
  h_night: "Everyone is waiting for you to say it. [E] Join them",
  h_ash: "Where the moon house burned. The ashes are still warm.",
  n1: "I already cracked mine! You know what, nobody got a single boil last year. It WORKS. Here, yours. I picked the biggest one.",
  n2: "One, two, three... *crack!* (This time yours is the one that goes flying. She brings it back.)",
  n_heart: "Crack! Two years without boils.",
  g1: "I did the embers! I made two cans. Last year I showed you. This year we both do it.",
  g2: "(The moon comes up over the ridge. Nobody shouts. The village head opens his mouth, closes it, and nods at you.)",
  g_ask: "Everyone is looking at you.",
  g_shout: "\"The moon's up! Light it!\"",
  g_quiet: "\"...Shall we light it?\"",
  g_mina: "(Look at Mina.)",
  ga_shout: "(It comes out louder than you've ever been in your life. It echoes off the back hill. Somewhere, a dog answers.)",
  ga_quiet: "(You say it so quietly that only Mr. Dongsu hears. He turns round and says it again for you, not much louder. The fire goes up.)",
  ga_mina: "\"LIGHT IIIIIT!\" (She's been holding it in since last year.)",
  view: "[#ffd84a]The first full moon of the year[/]   The same fire. This time you know everyone standing around it.",
  l_ask: "What was it you tied on last year? \"{0}\", wasn't it. ...And? How did it go?",
  l_none: "You tied a wish on last year too. ...And? How did it go?",
  l_sleep: "(You start to answer and yawn instead. She laughs so hard she has to hold on to your arm.)",
  l_laugh: "(You think about it, and you're already laughing before you find an example. Everyone wants to know what's funny.)",
  l_eat: "(You think of steam, and somebody saying slow down. \"...Slowly,\" you say. She nods as if that were a whole sentence.)",
  l_rest: "(\"Some days I didn't do anything,\" you say. \"I know,\" she says. \"We saw. It was nice to see.\")",
  b_ask: "Does anything of yours go in the fire this year?",
  b_calendar: "Last year's calendar",
  b_envelope: "The envelope from the company",
  b_nothing: "Nothing. My hands are empty",
  ba_calendar: "(So many days with a circle around them. You hadn't noticed there were that many. You keep the page with the persimmons.)",
  ba_envelope: "(The letter is in a drawer. This is only the envelope, the part you couldn't bring yourself to open. It burns like any other paper.)",
  ba_nothing: "(You hold up both hands to show them. The village head holds up his. \"Me neither,\" he says. \"First time in years.\")",
  y_ask: "This year's wish paper isn't for you. Who is it for?",
  y_knee: "Let Grandma Boksun's knees hurt a little less",
  y_phone: "Let Mr. Dongsu's phone ring every Sunday",
  y_summer: "Let Mina have the whole summer with her mom and dad",
  y_bus: "For someone I don't know: don't miss the last bus",
  ya_knee: "Mine?! What are you wasting it on that for. ...(She rubs her knee.) It's better already. Must be the fire.",
  ya_phone: "(Mr. Dongsu reads it over your shoulder, and looks at the fire for a long time.) ...It's got my name on it. That's embarrassing. ...Tie it higher.",
  ya_summer: "I wrote the same thing! The SAME thing! Tie them together. Then it's twice as strong.",
  ya_bus: "Somebody you don't know. (She ties the knot herself, twice.) Somebody wrote me one like that, the winter before you came. I always wondered if it worked.",
  e_mayor: "That's that, then. Winter's over the hump. Spring will find its own way here. It knows the road now.",
  e_heart: "You said it, and the fire went up.",
  e_diary: "Daeboreum. They waited for me to say it. My wish paper was for someone else: \"{0}\"",
  a_page: "One more year",
  a_snow: "Facing the Bus Stop",
  ah_snow: "Go out to Mina on the day of the first snow.",
  a_dongji: "One More Bowl",
  ah_dongji: "Serve the solstice porridge in your own yard.",
  a_moon: "You Say When",
  ah_moon: "Light the moon house in the second winter.",
  i_rosa_0: "Same cold as last year. Doesn't feel like it, though, does it?",
  i_rosa_1: "I put two cushions out now. One's yours. It's been yours a while.",
  i_theo_0: "Fire's lit. Come in or shut the door. ...Come in.",
  i_theo_1: "She sent gloves. City ones. They work fine.",
  i_mina_0: "I say good morning to the snowman every day. It's rude if you don't.",
  i_mina_1: "Are you going to be here in spring? Just checking. I check everybody.",
  i_mayor_0: "Snow on my roof, and I haven't gone up to shovel it. Dongsu took my ladder away. Good man.",
  i_mayor_1: "I had nothing to announce this morning, so I just said the weather was nice. Six people waved.",
  i_myeong_0: "I brought back a jar of seawater. Don't ask me why. It's on the counter.",
  i_myeong_1: "Two hot packs. One's free. No, I didn't get the price wrong.",
  i_hangyeol_0: "The address book is full. I started a second one. Yours is on the first page of both.",
  i_hangyeol_1: "The road ices over at the bend. I get off and walk the bike. Nobody has ever complained that the mail was slow.",
};
const wt = (k, a) => WT[k].replace('{0}', a);
function W2() { const w = G.story.second || (G.story.second = {}); return Object.assign(w, Object.assign({ due: -1, on: false, snowTalked: false, rolled: 0, snowDone: false, snowMissed: false, prep: 0, memory: null,
  dongjiDone: false, dongjiMissed: false, wood: 0, bureom: false, jwibul: false, lit: false, moonDone: false, moonDay: -1, said: null, burned: null, wishFor: null }, w)); }
const w2On = () => !!(G.story.second && G.story.second.on), w2Day = (day = G.day) => day - (G.story.seasonStart || 1) + 1, w2Date = n => (G.story.seasonStart || 1) + n - 1;
const W2R = { prep: 3, dongji: 5, build: 8, moon: 10 }, SNOW_AT = [-1.0, -3.6], YPOT = [5.1, -1.6], YTABLE = [3.2, -1.8], YBOWL = [-1.45, -1.5];
const POT_CROWD = [[0.95, 0.2], [-3.4, 0.35], [-2.6, 0.5], [-1.7, 0.55], [-0.7, 0.85], [0.3, 0.9]], FIRE_CROWD = [[-1.5, -0.2], [1.5, -0.1], [0.95, -0.95], [2.3, -0.45], [-0.9, -0.95], [-2.3, -0.55]];
const w2SnowNow = () => w2On() && !W2().snowDone && w2Day() === 1 && G.hour >= 7 && G.hour < 18;
const w2PotOut = () => w2On() && !W2().dongjiDone && w2Day() >= W2R.prep && w2Day() <= W2R.dongji;
const w2ServeNow = () => w2PotOut() && w2Day() === W2R.dongji && G.hour >= 16 && G.hour < 21;
const w2CanPrep = () => w2PotOut() && !w2ServeNow() && W2().prep < 3 && G.hour >= 6 && G.hour < 20;
const w2MoonOpen = () => w2On() && !W2().moonDone && w2Day() >= W2R.build, w2Built = () => W2().wood >= woodNeed();
const w2Night = () => w2MoonOpen() && w2Day() >= W2R.moon && G.hour >= 19, w2Gather = () => w2Night() && w2Built(), w2Fire = () => w2On() && W2().moonDone && G.day === W2().moonDay && G.hour >= 19;   // they stay by the fire that night
const w2Away = id => w2On() && villagerProgress(id).met && ((id === 'mina' && w2SnowNow()) || w2ServeNow() || w2Gather() || w2Fire());
const w2Bowl = () => !w2On() || !W2().dongjiDone || W2().dongjiMissed ? null : w2Day() === W2R.dongji ? 'extra_bowl' : w2Day() === W2R.dongji + 1 ? 'extra_bowl_empty' : null;
function w2Daljip() {
  if (!w2On() || S().season !== 0) return null; const w = W2(), f = 'daljip_fire_' + (Math.floor(performance.now() / 160) % 2);
  return w.moonDone ? (G.day === w.moonDay && G.hour >= 19 ? f : 'daljip_ash') : w.lit ? f : !w2MoonOpen() ? null : w2Built() ? 'daljip_built' : 'daljip_frame';
}
function w2Turn(newDay) {
  if (S().season !== 3 || !En().partyDone || w2On()) return false; const w = W2();
  if (w.due < 0) { w.due = newDay + 1; return false; } if (newDay < w.due) return false;
  w.on = true; S().season = 0; G.story.seasonStart = newDay; return true;
}
function w2Morning(newDay) {
  if (!w2On()) return null; const w = W2(), d = w2Day(newDay);
  if (d > 1 && !w.snowDone) { w.snowDone = w.snowMissed = true; w.rolled = 3; return WT.s_missed; }
  if (d > W2R.dongji && !w.dongjiDone) { w.dongjiDone = w.dongjiMissed = true; add('Red Bean Porridge', 1); return WT.v_missed; }
  return d === W2R.dongji + 1 && !w.dongjiMissed ? WT.bowl_morning : null;
}
function w2Broadcast(day) {
  const w = W2(), d = w2Day(day); if (!w2On()) return w.due === day + 1 ? WT.b_due : null;
  return d === 1 ? WT.b_snow : d === W2R.prep ? WT.b_prep : d === W2R.dongji && !w.dongjiDone ? WT.b_dongji : w.moonDone ? null : d === W2R.build ? WT.b_build : d === W2R.moon ? WT.b_moon : d > W2R.moon && d % 2 === 0 ? WT.b_moon_late : null;
}
function w2Next() {
  const w = W2(); if (!w2On()) return w.due > G.day ? wt('next_due', w.due) : null;
  if (w2Day() <= W2R.dongji && !w.dongjiDone) return wt('next_dongji', w2Date(W2R.dongji)); if (w.moonDone) return WT.next_done;
  return w2Day() <= W2R.moon ? wt('next_moon', w2Date(W2R.moon)) : WT.next_wait;
}
const wv = (id, k) => id ? [vName(id), [WT[k]], vFace(id)] : ['', [WT[k]], null];
const pickFrom = (title, prefix, ids, done) => choose(title, ids.map(i => WT[prefix + i]), i => done(ids[i]));
function w2Use(kind) {
  const w = W2();
  if (kind === 'snow') {
    if (!w2SnowNow()) { toast(WT.s_look, 3); return; }
    if (!w.snowTalked) { const dyed = (Su().dyeDay ?? -1) >= 0 && Su().dyeWish;
      talkChain([wv('mina', 's_mina'), ...(dyed ? [wv(null, 's_nail'), wv('mina', 's_left'), wv(null, 'w_' + Su().dyeWish)] : [wv('mina', 's_plain'), wv(null, 's_half')]), wv('mina', 's_go')], () => { w.snowTalked = true; }); return; }
    if (!useEnergy(2)) return; w.rolled++; doAction('harvest', SNOW_AT[0], SNOW_AT[1]); sfx('plant'); toast(`${WT['roll' + w.rolled]}  (${w.rolled}/3)`, 2.5);
    if (w.rolled >= 3) { w.snowDone = true; say(vName('mina'), [WT.s_name], vFace('mina'), () => { report('rite', 'snow2'); passTime(60); G.log.riteNote = WT.s_diary; changeHeart(3, WT.s_heart); requestWave(false); save(); }); }
  } else if (kind === 'pot') {
    if (w2ServeNow()) {
      sfx('water', 0.5); talkChain([...(w.prep < 3 ? [wv(null, 'v_help')] : []), ...['mina', 'mayor', 'theo', 'myeong', 'hangyeol', 'rosa'].filter(id => villagerProgress(id).met).map(id => wv(id, 'v_' + id)), wv('rosa', 'v_extra')], () => {
        w.dongjiDone = true; report('rite', 'dongji2'); passTime(60); G.hunger = 100; G.log.meals = (G.log.meals || 0) + 1; G.log.riteNote = WT.v_diary; changeHeart(5, WT.v_heart); requestWave(true); showAnnounce(`[#ffd84a]${WT.v_title}[/]\n\n${WT.v_card}`, 7); save(); }); return; }
    if (!w2CanPrep() || !useEnergy(2)) return; w.prep++; sfx(w.prep === 2 ? 'water' : 'plant', 0.6); doAction('harvest', YPOT[0], YPOT[1]);
    const who = ['rosa', 'theo', 'mina'][w.prep - 1];
    say(vName(who), [WT['p' + w.prep]], vFace(who), w.prep < 3 ? null : () => pickFrom(Rt().dongjiMemory ? wt('m_ask_last', MEMORY[Rt().dongjiMemory][0]) : WT.m_ask, 'm_', ['rain', 'bench', 'song'], id => {
      w.memory = id; G.log.riteNote = WT['d_' + id]; say(vName('rosa'), [WT.m_after], vFace('rosa')); }));
  } else if (kind === 'bowl') toast(w2Bowl() === 'extra_bowl' ? WT.bowl_full : WT.bowl_empty, 3.5);
  else if (kind === 'daljip') {
    const tally = () => `${w.wood}/${woodNeed()}`;
    if (w2MoonOpen() && !w2Built()) {
      const have = G.inv.Wood || 0; if (!have) { toast(wt('no_wood', tally()), 3); return; }
      const n = Math.min(have, woodNeed() - w.wood); w.wood += n; remove('Wood', n); doAction('harvest', DALJIP[0], DALJIP[1]); burst('dust', DALJIP[0], DALJIP[1]);
      if (!w2Built()) { toast(wt('stack', tally()), 2.5); return; } G.log.pumasi = true; say(vName('mayor'), [WT.built1, WT.built2], vFace('mayor')); return; }
    if (w2Gather()) { w2Ceremony(); return; } toast(w.moonDone ? WT.h_ash : w2Hint('daljip'), 3);
  }
}
function w2Ceremony() {
  const w = W2(), wish = () => pickFrom(WT.y_ask, 'y_', ['knee', 'phone', 'summer', 'bus'], id => { w.wishFor = id;
    talkChain([wv(id === 'phone' ? 'theo' : id === 'summer' ? 'mina' : 'rosa', 'ya_' + id), wv('mayor', 'e_mayor')], () => { w.lit = w.moonDone = true; w.moonDay = G.day; report('rite', 'moon2'); G.log.riteNote = wt('e_diary', WT['y_' + id]); changeHeart(6, WT.e_heart); requestWave(true); save(); }); });
  const burn = () => pickFrom(WT.b_ask, 'b_', ['calendar', 'envelope', 'nothing'], id => { w.burned = id; say('', [WT['ba_' + id]], null, wish); });
  const last = () => say(vName('rosa'), [Rt().wish ? wt('l_ask', WISH[Rt().wish][0]) : WT.l_none], vFace('rosa'), () => Rt().wish ? say('', [WT['l_' + Rt().wish]], null, burn) : burn());
  const rise = () => say('', [WT.g2], null, () => pickFrom(WT.g_ask, 'g_', ['shout', 'quiet', 'mina'], id => { w.said = id; say('', [WT['ga_' + id]], null, () => {
    w.lit = true; sfx('fire_whoosh'); panel = { kind: 'view', layers: ['rite_moon'], caption: WT.view, onClose: last }; }); }));
  if (w.jwibul) rise(); else say(vName('mina'), [WT.g1], vFace('mina'), () => { jwibul = { t: 0, done: () => { w.jwibul = true; rise(); } }; });
}
function w2Near() {
  if (G.scene !== 'farm' || !w2On() || S().season !== 0) return null;
  if (W2().rolled > 0 || w2SnowNow()) if (near(SNOW_AT[0], SNOW_AT[1] + 0.2, 1.6)) return 'snow';
  if (w2PotOut() && near(YPOT[0], YPOT[1] + 0.2, 1.4)) return 'pot'; if (w2Bowl() && near(YBOWL[0], YBOWL[1] - 0.3, 1.2)) return 'bowl';
  return w2Daljip() && near(DALJIP[0], DALJIP[1] - 0.2, 1.6) ? 'daljip' : null;
}
function w2Hint(k) {
  const w = W2();
  if (k === 'snow') return !w2SnowNow() ? '[E] Look' : !w.snowTalked ? WT.h_snow : `${WT.h_roll} (${w.rolled}/3)`;
  if (k === 'pot') return w2ServeNow() ? WT.h_serve : w2CanPrep() ? WT['h_pot' + w.prep] : wt('h_ready', w2Date(W2R.dongji));
  if (k === 'bowl') return '[E] Look';
  return w.moonDone ? '[E] Look' : !w2Built() ? wt('h_build', `${w.wood}/${woodNeed()}`) : w2Night() ? WT.h_night : wt('h_wait', Math.max(G.day, w2Date(W2R.moon)));
}
function w2Talk(v) {
  const w = W2(); if (v.id !== 'mina' || w.bureom || w2Day() !== W2R.moon || G.hour >= 18) return false;
  say(v.name, [WT.n1, WT.n2], villagerSprite(v), () => { w.bureom = true; sfx('bureom_crack'); changeHeart(1, WT.n_heart); }); return true;
}
function w2Draws(c, draws) {
  if (G.scene !== 'farm' || !w2On() || S().season !== 0) return;
  const put = (k, at, z) => draws.push([z ?? at[1], () => sprite(c, 'World/' + k, at[0], at[1], 1, 'bottom')]);
  const crowd = (at, offs, z) => [...SPRING_CROWD, 'hangyeol'].forEach((id, i) => { if (villagerProgress(id).met) draws.push([z ?? at[1] + offs[i][1], () => sprite(c, vFace(id), at[0] + offs[i][0], at[1] + offs[i][1] + 0.45)]); });
  if (W2().rolled > 0) put('snowman_' + (Math.min(3, W2().rolled) - 1), SNOW_AT);
  if (w2SnowNow()) draws.push([SNOW_AT[1], () => sprite(c, vFace('mina'), SNOW_AT[0] - 1.1, SNOW_AT[1] + 0.5)]);
  if (w2PotOut()) put('rite_pot', YPOT); if (w2ServeNow()) { put('dongji_table', YTABLE); crowd(YPOT, POT_CROWD); }
  if (w2Bowl()) put(w2Bowl(), YBOWL, -2.4); const d = w2Daljip(); if (d) put(d, DALJIP); if (w2Gather() || w2Fire()) crowd(DALJIP, FIRE_CROWD);
}

const onBedding = () => G.scene === 'home' && Math.abs(G.px + 3.72) < 0.9 && Math.abs(G.py - 0.06) < 1.0;   // H-1: the yo on the araetmok

// ------------------------------------------------------------------ day end (DataManager.EndDay)
function trySleep() {
  if (G.hour < 18 && G.energy > maxEnergy() * 0.25) { toast("It's too early to sleep. (You can sleep after 18:00)"); return; }
  endDay(false);
}
function endDay(passedOut) {
  const lines = []; let delta = 0;
  const facts = { passedOut, lateNight: !passedOut && G.hour >= 24, onTime: !passedOut && G.hour < 24, meals: G.log.meals, harvested: G.log.harvested,
                  talked: G.log.talked || 0, drank: G.log.drank, exhausted: G.log.exhausted, starved: G.log.starved, rested: !!G.log.rested,
                  pumasi: !!G.log.pumasi, saecham: !!G.log.saecham, masil: !!G.log.masil, riteNote: G.log.riteNote };
  const wasOpen = [F().open, Lk().open, Hl().open], seasonBefore = S().season;
  if (passedOut) { delta -= 8; lines.push('Passed out from exhaustion  [#ff8080]-8[/]'); const lost = Math.min(Math.floor(G.gold / 10), 100); if (lost) { G.gold -= lost; lines.push(`Someone carried you home... you lost ${lost}G`); } }
  else if (G.hour < 24) { delta += 4; lines.push('Went to bed on time  [#9dff9d]+4[/]'); report('sleep_early'); }
  else { delta -= 2; lines.push('Stayed up too late  [#ff8080]-2[/]'); }
  if (G.log.meals) { delta += 3; lines.push('Ate proper meals  [#9dff9d]+3[/]'); }
  if (G.log.drank) { delta += 1; lines.push('Drank fresh water  [#9dff9d]+1[/]'); }
  if (!G.log.exhausted) { delta += 3; lines.push("Didn't overwork  [#9dff9d]+3[/]"); } else { delta -= 3; lines.push('Worked until exhausted  [#ff8080]-3[/]'); }
  if (G.log.starved) { delta -= 5; lines.push('Went hungry or thirsty  [#ff8080]-5[/]'); }
  if (G.log.harvested) { delta += 2; lines.push(`Harvested ${G.log.harvested} crops  [#9dff9d]+2[/]`); }
  { const j = Jg();   // K-2: a warm floor, and the jars count the day's sun or rain
    if (j.fireToday && !passedOut) { facts.warm = true; delta += 2; lines.push('Slept on a warm floor  [#9dff9d]+2[/]'); }
    { const a = Au(); if (a.peppers && a.matOut && !G.raining && !G.snowing) a.sun = (a.sun || 0) + 1; }   // F-3c
    if (j.lidsOpen) for (const jar of j.jars) if (jar.start >= 0 && !jar.oiji) { if (G.raining || G.snowing) jar.rain++; else jar.care++; }
    j.fireToday = false; }
  if (wishKept(Rt().wish, facts)) { delta += 1; facts.wishLine = WISH[Rt().wish][1]; }
  changeHeart(delta);
  G.hunger = Math.max(0, G.hunger - 15); G.thirst = Math.max(0, G.thirst - 20); G.health = Math.min(100, G.health + 30);

  // seasons of the heart
  const before = S().season; let after = before;
  const holdSpring = before === 0 && !w2On() && !Rt().boreumDone;   // K-4: spring only after the Daeboreum night
  if (holdSpring && G.heart >= 17.5 && Rt().boreumDay < 0 && G.day + 1 >= RITE.scheduleFrom) { Rt().boreumDay = Math.max(G.day + 1 + RITE.notice, RITE.earliest); lines.push(`Spring is at the door. The village will greet it on Jeongwol Daeboreum (day ${Rt().boreumDay}).`); }
  { const sl = springMorning(G.day + 1); if (sl) lines.push(sl); if (G.raining && isSpring()) waterSeedbed(G.day + 1); }   // F-1
  { const sl = summerMorning(G.day + 1); if (sl) lines.push(sl); const nl = nailMorning(G.day + 1); if (nl) lines.push(nl); const al = autumnMorning(G.day + 1); if (al) lines.push(al); }   // F-2a, F-2c
  if (before < 3 && seasonClosed(before, G.day + 1)) { after = before + 1; G.story.seasonStart = G.day + 1; G.heart = Math.max(G.heart, THRESH[after]); }   // F-0: after the season's last rite, one step forward
  S().season = after; S().highest = Math.max(S().highest, after); if (after >= 3) unlock('season_autumn');
  autumnBegin(G.day + 1);   // F-3a
  const again = w2Turn(G.day + 1);   // F-4b: after the housewarming, winter comes round again
  if (again) { after = 0; requestWave(true); const a = Au(); if (a.peppers) { const n = a.peppers / 2; a.peppers = 0; a.sun = 0; a.matOut = false; add('Gochugaru', n); lines.push(wt('chilies', n)); } }
  { const wl = w2Morning(G.day + 1); if (wl) lines.push(wl); }
  if (after > before) requestWave(true); else if (delta >= 4) requestWave(false);
  if (before === 0 && after >= 1 && Rt().boreumDone && unlock('demo_end')) demoEndPending = true;   // K-5: the demo ending
  // weather follows mood
  let chance = [0.3, 0.3, 0.15, 0.25][after]; if (delta >= 6) chance *= 0.5; else if (delta < 0) chance = Math.min(0.9, chance + 0.3);
  const wet = sumForcedRain(G.day + 1) ?? autForcedRain(G.day + 1) ?? (w2On() ? { 1: true, 5: false, 10: false }[w2Day(G.day + 1)] : null) ?? Math.random() < chance; G.snowing = wet && after === 0; G.raining = wet && after !== 0; if (G.raining && takeInMat()) lines.push('It rained before dawn. Somebody has already moved your chilies under the eaves');
  // farm growth
  const earth = perk('earth'); let matured = 0;
  for (const k in G.crops) {
    const c = G.crops[k]; const def = CROPS[c.id];
    if (c.watered && !mature(c) && after >= def.season) { c.days++; if (!mature(c) && Math.random() < 0.1 * earth) c.days++; if (mature(c)) matured++; }
    c.watered = G.raining;
  }
  for (const k in G.tiles) G.tiles[k].wet = G.raining;
  if (!G.raining && unlocked('favor_water') && ((G.day + 1) * 7 + 3) % 2 === 0) {   // Mina's pumasi: some mornings she waters a few crops
    let w = 0; for (const k in G.crops) { const c = G.crops[k]; if (w >= 6 || c.watered || mature(c)) continue; c.watered = true; if (G.tiles[k]) G.tiles[k].wet = true; w++; }
    if (w) lines.push(`Small footprints by the field: Mina watered ${w} crop(s) this morning`);
  }
  // plots: an open plot left empty overnight rests (rich soil); the compost heap turns every two things into a bag
  let rested = 0;
  for (const p of PLOTS) { if (!plotOpen(p)) continue; const has = Object.keys(G.crops).some(k => { const [x, y] = k.split(',').map(Number); return plotAt(x, y) === p; });
    if (has) G.restedPlots = G.restedPlots.filter(id => id !== p.id); else if (!G.restedPlots.includes(p.id)) { G.restedPlots.push(p.id); rested++; } }
  if (rested) lines.push(`${rested} plot(s) rested overnight (rich soil for the next crop)`);
  const made = Math.floor(G.compostPoints / 2); if (made) { G.compostPoints -= made * 2; G.compostReady = Math.min(20, G.compostReady + made); lines.push(`The compost heap made ${made} bag(s) of compost`); }
  const bloom = perk('bloom'); if (bloom) { delta += bloom; lines.push(`The dokkaebi fire kept the room warm all night  [#9dff9d]+${bloom}[/]`); changeHeart(bloom); }
  // market + resources + log
  const cands = Object.values(CROPS).filter(c => c.season <= after).map(c => c.harvest);
  G.market = { demand: cands[Math.floor(Math.random() * cands.length)], haggle: 0, haggled: false, sold: {} };
  G.cleared = []; G.log = { harvested: 0, meals: 0, exhausted: false, starved: false, drank: false, talked: 0, rested: false, pumasi: false, saecham: false, masil: false };
  G.energy = passedOut ? maxEnergy() * 0.5 : maxEnergy();
  G.day++; G.hour = 6; G.minute = 0; G.warnedMid = false;

  if (villagerProgress('hangyeol').met) report('villager_met', 'hangyeol');
  if (sharedPhotos()) lines.push('In your mailbox: a photo the neighbors took. On the back, "You were missed, so here."');   // F-2c
  let header = `[${SEASON_COLOR[after]}]${SEASONS[after]}, Day ${G.day}[/]\n` + (G.snowing ? 'Soft snow is falling.' : G.raining ? "It's raining. The fields are watered." : (delta >= 6 ? 'A clear morning. Yesterday was a good day.' : 'A clear morning.'));
  if (matured) header += `\n${matured} crop(s) are ready to harvest!`;
  if (after > before) header = `[${SEASON_COLOR[after]}]${SEASONS[after]} has come[/]\n${ARRIVAL[after]}\n[#9dff9d]Now growing: ${Object.values(CROPS).filter(c => c.season === after).map(c => c.harvest).join(', ')}[/]`;
  else if (again) header = `[${SEASON_COLOR[0]}]${WT.title}[/]\n${WT.arrive}`;
  else if (after < before) header = `[#c8d8ff]A cold snap...[/]\nYou pushed yourself too hard. It feels like ${SEASONS[after]} again. Some crops stopped growing for now.`;
  const [fDelta, fHead0] = forestMorning(lines);
  let fHead = fHead0;
  if (lakeCheckOpen()) fHead = (fHead ? fHead + '\n' : '') + '[#8fd0ff]The gray reeds south-east of the farm turned green and parted.[/]\nA path leads down to the lake.';
  if (Lk().open) rollLakeForage();
  if (hillCheckOpen()) fHead = (fHead ? fHead + '\n' : '') + '[#ffb070]The thorns on the south lane turned into an arch of autumn leaves.[/]\nA path climbs up to Sunset Hill.';
  if (fDelta) { delta += fDelta; changeHeart(fDelta); }
  if (fHead) header += '\n' + fHead;
  if (G.raining) report('rain_morning');
  facts.delta = delta;
  const notes = lines.filter(l => !/^(Slept on a warm|Passed out|Went to bed|Stayed up|Ate proper|Drank fresh|Didn't overwork|Worked until|Went hungry|Harvested)/.test(l)).map(l => l.replace(/\s*\[#[0-9a-f]{6}\][+-]\d+\[\/\]/g, ''));
  sfx('page', 0.8);
  showAnnounce(`${header}\n\n[#e8d8b0]— Yesterday's diary —[/]\n${diaryLines(facts, G.day - 1).join('\n')}\n[#ff8fb1]${diaryMood(delta)}[/]` +
               (notes.length ? `\n\n[#c8c0b0]${notes.join('\n')}[/]` : '') + todayPreview(after), 10);
  queueBroadcast(broadcastLines({ day: G.day, before: seasonBefore, after, raining: G.raining, snowing: G.snowing,
    forestOpened: !wasOpen[0] && F().open, lakeOpened: !wasOpen[1] && Lk().open, hillOpened: !wasOpen[2] && Hl().open,
    mejuSeason: after === 0 && !Jg().jars.some(x => x.start >= 0) && !Jg().hung.length, lidsOpen: Jg().lidsOpen, helpWanted: helpWanted(), rite: w2Broadcast(G.day) || riteBroadcast(G.day) || springBroadcast(G.day) || summerBroadcast(G.day) || autumnBroadcast(G.day) || (En().partyDay >= 0 && !En().partyDone && G.day >= En().partyDay ? (G.day === En().partyDay ? ET.cast_first : ET.cast_again) : null) || (shopClosed() ? 'Happy Mart is closed today. The owner has gone to the sea. I repeat: to the sea!' : null) }));
  letters();
  save();
}
function todayPreview(season) {
  const tips = [];
  const ripe = Object.values(G.crops).filter(mature).length; if (ripe) tips.push(`${ripe} crop(s) ripe`);
  const tm = Object.values(G.crops).filter(c => !mature(c) && season >= CROPS[c.id].season && c.days + 1 >= CROPS[c.id].days).length;
  if (tm) tips.push(`${tm} crop(s) ripen tomorrow if watered`);
  if (season > 0 && season < 3 && PACE.days[season] - seasonDays() <= 2) tips.push(`${SEASONS[season + 1]} feels close`);
  const ms = VILLAGERS.find(v => vNext(v)?.kind === 'Masil' && vReady(v)); if (ms) tips.push(`${ms.name} would like a visit this evening (masil)`);
  if (unlocked('starhill') && !G.raining && !G.snowing) tips.push('Clear skies tonight: the star vine will grow');
  const left = 6 - PHOTOS.filter(p => p.season === season && S().photos.includes(p.id)).length; if (left) tips.push(`${left} ${SEASONS[season]} photo(s) left [P]`);
  return tips.length ? '\n\n[#ffd84a]Today[/]  ' + tips.slice(0, 3).join('  ·  ') : '';
}
function letters() {
  if (G.day >= 4 && unlock('letter1')) {
    ask('A letter from the city', '"It\'s your old boss. We\'re short-staffed. Come back this weekend, just two days. I\'ll pay 400G."\n[#c8c0b0](Accept: +400G, but the gray creeps back.)[/]', null,
      () => { addGold(400); G.energy *= 0.5; changeHeart(-12, 'You worked all weekend. The gray creeps back in.'); },
      () => changeHeart(5, 'You wrote back: "No, thank you." It felt good.'), 'Accept', 'Decline');
  } else if (G.day >= 10 && unlocked('letter1') && unlock('letter2')) {
    ask('A letter from the city', '"Final offer. Full-time position, 1500G signing bonus."\n[#c8c0b0](Accept: +1500G. The city will take its toll.)[/]', null,
      () => { addGold(1500); changeHeart(-25, 'Your phone buzzes all night. Everything looks gray again.'); },
      () => { changeHeart(8, 'You tore up the letter. This is home now.'); unlock('chose_village'); }, 'Accept', 'Tear it up');
  }
}

// ------------------------------------------------------------------ scenes / travel
function go(scene, x, y) {
  if (scene === 'home' || G.scene === 'home') sfx('door_slide', 0.8);
  G.scene = scene; G.px = x; G.py = y; panel = null; fishing = null;
  if (G.spirit) { G.spirit.x = x - 0.8; G.spirit.y = y + 0.8; }
  if (scene === 'forest' && F().forageDay !== G.day) rollForage();
  if (scene === 'lake' && Lk().forageDay !== G.day) rollLakeForage();
  if (scene === 'market') {
    if (isMarketDay(G.day)) toast("It's market day! Stalls line the lane, and the old farmer by the green tarp is up for some haggling.", 4);
    else toast(`Today's demand: ${G.market.demand} (+50%)` + (G.market.haggle ? `  |  Haggle bonus +${Math.round(G.market.haggle * 100)}%` : '') + `   Next market day: ${daysUntilMarket(G.day) === 1 ? 'tomorrow' : 'in ' + daysUntilMarket(G.day) + ' days'}`, 4);
  }
  if (scene === 'haggle') {
    if (G.market.haggled) { haggle = { done: true, text: "You've already haggled today.\nCome back next market day!", t: 2.5 }; }
    else haggle = { v: 0, dir: 1, done: false };
  }
  if (scene === 'hill') { if (S().starsDay !== G.day) { S().starsDay = G.day; S().starsTonight = 0; } G.stars = []; G.starTimer = 1.5; report('starhill'); toast('You climb the glowing vine... the whole sky opens up.'); }
}
function objectsFor(scene) {
  if (scene !== 'farm') return [];
  const o = [];
  for (const [x, y, ch] of MAPCELLS) {
    const kind = ch === 'T' ? 'tree' : ch === 'r' ? 'rock' : ch === 'a' ? 'apple' : null;
    if (kind) o.push({ kind, x: x + 0.5, y: y + 0.5, key: 'm' + x + ',' + y });
  }
  return o.filter(ob => !G.cleared.includes(ob.key));
}
function gather(ob) {
  if (ob.kind === 'apple') { G.cleared.push(ob.key); add('Apple'); toast('Picked up an Apple. (Right-click / F to eat)'); return; }
  if (!useEnergy(8)) { G.px += (G.px - ob.x) * 0.3; G.py += (G.py - ob.y) * 0.3; return; }
  G.cleared.push(ob.key);
  const item = ob.kind === 'tree' ? 'Wood' : 'Stone'; add(item);
  if (Math.random() * 100 < 10 * (0.5 + G.heart / 100)) {
    const sp = ob.kind === 'tree' ? 'Sunshine Shard' : "Earth's Breath"; add(sp);
    toast(`[#ffe28a]You found ${sp}![/]`);
  } else toast(`+1 ${item}`, 1.5);
}

// ------------------------------------------------------------------ interaction (E)
function near(x, y, r) { return Math.hypot(G.px - x, G.py - y) <= r; }
function interact() {
  { const su = summerSpot() || autumnSpot() || folkSpot(); if (su) { su[1](); return; } }   // F-2a
  if (G.scene === 'sunset') {
    if (near(HRACK[0], HRACK[1], 1.5)) { useRack(); return; }
    if (near(HBENCH[0], HBENCH[1], 1.6)) {
      const [layers, caption] = panoramaLayers(); panel = { kind: 'view', layers, caption };
      if (Hl().restDay !== G.day) { Hl().restDay = G.day; G.log.rested = true; changeHeart(2, 'You sat in the pavilion and watched the sun go down over the valley.'); }
    }
    return;
  }
  if (G.scene === 'lake') {
    { const v = VILLAGERS.find(v => vIn(v) && near(...vPos(v), 1.0)); if (v) { talk(v); return; } const ch = choreNear(); if (ch) { useChore(ch); return; } }   // F-2b
    const spot = LFISH.find(([x, y]) => near(x, y, 1.3)); if (spot || (fishing && fishing.lake)) { fish(spot || fishing.at, true); return; }
    if (near(LSTEPS[0], LSTEPS[1], 1.3)) { releaseFish(); return; }
    if (near(LBENCH[0], LBENCH[1], 1.3)) { if (Lk().restDay !== G.day) { Lk().restDay = G.day; G.log.rested = true; changeHeart(2, 'You sat under the willow and watched the water.'); } else toast("The willow sways. You've already rested here today."); return; }
    return;
  }
  if (G.scene === 'forest') {
    if (near(FSEAT[0], FSEAT[1], 1.6) && trySamjit()) return;   // F-1
    if (near(FSEAT[0], FSEAT[1], 1.3)) {
      G.thirst = 100; G.log.drank = true; const cap = waterCap(); if (cap) G.water = cap;
      if (F().restDay !== G.day) { F().restDay = G.day; G.log.rested = true; changeHeart(2, 'You sat by the spring and listened to the forest.'); }
      else toast("You drink from the spring. It's cool and clear.");
      return;
    }
    if (near(FTREE[0], FTREE[1] + 0.6, 2.2)) { toast(F().treeAwake ? 'The old zelkova rustles softly. Its shade is cool and green.' : `The old zelkova on its stone platform is asleep, gray to its roots. Maybe if the clearings around it came back to life... (${forestRestored()}/3)`, 4); return; }
    return;
  }
  if (G.scene === 'farm') {
    { const v = VILLAGERS.find(v => vIn(v) && near(...vPos(v), 1.0) && !(v.id === 'mina' && (gathering() || byTheFire()))); if (v) { if (!riteTalk(v)) talk(v); return; } const ch = choreNear(); if (ch) { useChore(ch); return; }
      const wn = w2Near(); if (wn) { w2Use(wn); return; } const rn = riteNear(); if (rn === 'pot') { useRitePot(); return; } if (rn === 'gate') { useGate(); return; } if (rn === 'daljip') { useDaljip(); return; } }
    if (near(COMPOST[0], COMPOST[1], 1.4)) { useHeap(); return; }
    { const s = jangSpot(); if (s === 'agungi') { useAgungi(); return; } if (s === 'rack') { useMejuRack(); return; } if (s === 'jars') { useJangdok(); return; } }
    if (isSpring()) {   // F-1
      if (monaegiNow() && near(PLANT_AT[0], PLANT_AT[1], 1.3)) { plantRow(); return; }
      if (!Sp().monaegiDone && springDay() >= SPR.notice && near(SEEDBED[0], SEEDBED[1] + 0.35, 1.3)) { useSeedbed(); return; }
      if (near(SLUICE[0], SLUICE[1] + 0.35, 1.3)) { useSluice(); return; }
    }
    if (near(WELL[0], WELL[1] - 0.4, 1.3)) { sfx('well_bucket', 0.8); sfx('gulp', 0.7); G.thirst = 100; G.log.drank = true; report('drink'); const cap = waterCap(); if (cap) { G.water = cap; toast(`You drink cool water and fill your watering can. (${G.water}/${cap})`); } else toast('You drink cool, fresh water.'); return; }
    if (starVineOpen() && near(LADDER[0], LADDER[1] - 1.0, 1.2)) { go('hill', 0, -3.1); return; }
    if (near(POND[0], POND[1], 1.9)) { fish(); return; }
  } else if (G.scene === 'home') {
    { const h = homeSpot(); if (h) { h[1](); return; } }
    if (onBedding()) { trySleep(); return; }
  } else if (G.scene === 'market') {
    { const v = VILLAGERS.find(v => vIn(v) && near(...vPos(v), 1.0) && !(v.id === 'mina' && (gathering() || byTheFire()))); if (v) { if (!riteTalk(v)) talk(v); return; } const ch = choreNear(); if (ch) { useChore(ch); return; }
      const wn = w2Near(); if (wn) { w2Use(wn); return; } const rn = riteNear(); if (rn === 'pot') { useRitePot(); return; } if (rn === 'gate') { useGate(); return; } if (rn === 'daljip') { useDaljip(); return; } }
    if (near(-4.2, -2.0, 1.1)) { share(); return; }
    if (!roomAt(G.px, G.py) && near(TAP[0], TAP[1] + 0.3, 1.15)) { useTap(); return; }   // W-1
    if (isMarketDay(G.day) && near(HAGGLER[0], HAGGLER[1], 1.3)) { if (G.market.haggled) toast('"We\'ve struck our deal for today. Come back next market day!"', 2.5); else go('haggle', 0, 0); return; }
    if (near(STORE_KEEPER[0], STORE_KEEPER[1] - 0.9, 1.4)) { openShop(); return; }   // H-2: buy inside the corner store
    { const r = !roomAt(G.px, G.py) && ROOMS.find(r => near(r.entranceX, r.entranceY, 1.0)); if (r) { sfx(r.id === 'store' ? 'door_bell' : 'door_slide', 0.8); [G.px, G.py] = roomAnchor(r.id, 'arrive', [r.originX, r.originY]); return; } }
    { const vs = vSpotNear(); if (vs && useVillageSpot(vs)) return; }   // V-1: look, sit, listen
    if (Math.abs(G.px - 3.92) < 2 && G.py > 0.8 && G.py < 2.6) { toast("The corner store's stall. Step inside the store to buy and sell.", 2.5); return; }
  } else if (G.scene === 'hill') {
    if (near(0, -4.4, 1.4)) { go('farm', LADDER[0] - 0.6, LADDER[1] - 1.0); return; }
    if (near(5.1, -2.0, 1.5)) { if (S().benchDay === G.day) toast('You already watched the stars tonight.'); else { S().benchDay = G.day; G.log.rested = true; changeHeart(3, 'You sat on the bench and watched the stars.'); } }
  }
}
// ------------------------------------------------------------------ F-1: spring (SpringState.cs, SpringScenes.cs)
const SPR = { notice: 3, waterFrom: 4, waterSteps: 3, seedFrom: 4, seedGrow: 6, seedWater: 3, samjit: 7, azaleas: 3, monaegi: 19, plantSteps: 6 };
const HOPES = { slow: 'walking slowly', no: 'saying no when I need to', ask: 'asking for help', play: 'playing, just for fun' };
function Sp() { if (!G.story.spring) G.story.spring = { waterSteps: 0, watered: false, seedSown: -1, seedWaterDays: 0, seedLastWater: -1, samjitDone: false, hwajeonTo: null, hwajeonThanked: false, planted: 0, monaegiDone: false, monaegiMissed: false, hope: null }; return G.story.spring; }
const isSpring = () => S().season === 1;
const springDay = (d = G.day) => d - (G.story.seasonStart || 1) + 1;
const seedStage = (d = G.day) => { const p = Sp(); if (p.seedSown < 0) return 0; if (p.seedWaterDays >= SPR.seedWater && d >= p.seedSown + SPR.seedGrow) return 3; return p.seedWaterDays >= 1 ? 2 : 1; };
const samjitNow = () => isSpring() && springDay() === SPR.samjit && !Sp().samjitDone && G.hour >= 10 && G.hour < 16;
const monaegiNow = () => isSpring() && springDay() >= SPR.monaegi && !Sp().monaegiDone && G.hour >= 8 && G.hour < 17;
const SEEDBED = ANCHOR('seedbed', 5.3, -1.1), SLUICE = ANCHOR('sluice', 2.7, -7.25), PLANT_AT = ANCHOR('monaegi', 7.0, -6.6);
const SPRING_CROWD = ['rosa', 'theo', 'mina', 'myeong', 'mayor'];
const PLANT_CROWD_AT = [[-3.95, 0.1], [-3.25, 0.2], [2.2, 0.15], [3.3, 0.05], [4.6, -1.2]], SAMJIT_AT = [[-1.1, 1.2], [-2.1, 1.0], [-2.3, 0.1], [-0.2, 1.1], [-3.1, 0.6]];
const GIVE_LINE = {
  rosa: 'For me? ...He always gave me the last one too. (She eats it very slowly.)', theo: "Hmph. ...I'll save half. For when she visits.",
  mina: "For me?! I'm going to take it to Grandpa. He can have one bite.", myeong: "Me? I'm the one who sells things. Nobody gives me things. ...Thank you.",
  mayor: "Ha! The village head gets the last one? I'll announce it tomorrow." };
const THANKS_LINE = {
  rosa: 'That pancake on the hill... I dreamed of him that night. Smiling. Thank you, dear.', theo: "She called. I told her about the pancake. She laughed. ...First time I've heard her laugh in a year.",
  mina: 'Grandpa ate the WHOLE thing. He said it tasted like when he was little.', myeong: 'I put the pancake on the counter and just looked at it all afternoon. Silly, right?',
  mayor: 'I really did announce it. "The last pancake went to the village head." Ha!' };
function waterSeedbed(d) { const p = Sp(); if (p.seedSown < 0 || p.seedLastWater === d || seedStage(d) >= 3) return false; p.seedLastWater = d; p.seedWaterDays++; return true; }
function springMorning(newDay) {
  if (!isSpring()) return null;
  const p = Sp(), d = springDay(newDay);
  if (d >= SPR.monaegi && !p.watered) p.watered = true;
  if (d > SPR.monaegi && !p.monaegiDone) { p.monaegiDone = true; p.monaegiMissed = true; return 'While you were away, the village planted the paddy without you. "Next year, together!" says the note on your gate.'; }
  return null;
}
function springBroadcast(day) {
  if (!isSpring()) return null;
  const d = springDay(day), p = Sp(), md = (G.story.seasonStart || 1) + SPR.monaegi - 1;
  if (d === SPR.notice) return 'From tomorrow we let water into the paddies. Anyone with free hands, the sluice above the big paddy! And sow your rice seed in the seedbeds, everyone.';
  if (d === SPR.samjit - 1) return "Tomorrow is Samjitnal, the third of the third month. The azaleas are out on the back hill: Grandma Boksun is frying flower pancakes by the spring, late morning!";
  if (d === SPR.samjit && !p.samjitDone) return "Today's Samjitnal! Flower pancakes on the back hill, by the spring.";
  if (d === SPR.monaegi - 2) return `Rice planting is in two days (day ${md}). Look after your seedlings!`;
  if (d === SPR.monaegi - 1) return 'Rice planting tomorrow! Morning at the big paddy.';
  if (d === SPR.monaegi && !p.monaegiDone) return 'Today we plant the rice! Everyone to the big paddy, the line is waiting.';
  return null;
}
function useSeedbed() {
  const p = Sp(); if (!isSpring() || p.monaegiDone) return;
  if (p.seedSown < 0) {
    if (springDay() < SPR.seedFrom) { toast('An empty seedbed. Rice seed goes in once the village starts on the paddies.', 3); return; }
    p.seedSown = G.day; p.seedWaterDays = 0; p.seedLastWater = -1; sfx('plant');
    toast('You scatter rice seed over the trays (the village head gave every house a bag). Water it in the days ahead.', 4); return;
  }
  const st = seedStage();
  if (st < 3 && waterCap() > 0 && G.water > 0 && waterSeedbed(G.day)) { G.water--; sfx('water'); toast(['', 'Rice seed sown. Water it.', 'Green shoots in the seedbed.', 'The seedlings are ready to plant.'][seedStage()], 2.5); return; }
  if (st < 3 && p.seedLastWater === G.day) { toast('You already watered the seedbed today.', 2.5); return; }
  if (st < 3) { toast('You need water in your watering can (the well).', 2.5); return; }
  toast(`The seedlings are ready to plant. Rice planting is on day ${(G.story.seasonStart || 1) + SPR.monaegi - 1}.`, 3);
}
function useSluice() {
  const p = Sp();
  if (isSpring() && !p.watered && springDay() >= SPR.waterFrom && !p.monaegiDone) {
    if (!useEnergy(2)) return;
    p.waterSteps++; const done = p.waterSteps >= SPR.waterSteps; if (done) { p.watered = true; p.wateredBySelf = true; }
    sfx(done ? 'tap_water' : 'till', 0.8);
    toast(['You clear the dead leaves out of the ditch.', 'The village head pulls the board up at the sluice. Water rushes in.', 'You patch the levee where it leaks. The paddy fills, silver.'][Math.min(2, p.waterSteps - 1)], 3);
    if (done) changeHeart(2, 'Water in the paddies. The frogs will be loud tonight.');
    return;
  }
  toast(p.watered ? 'Water trickles in through the sluice.' : `The sluice for the big paddy. The village lets water in from day ${(G.story.seasonStart || 1) + SPR.waterFrom - 1}.`, 3);
}
function plantRow() {
  if (!monaegiNow() || !useEnergy(2)) return;
  const p = Sp(); p.planted++; sfx('plant');
  toast(['"Line!" The rope moves down a step.', 'Three seedlings, pressed into the mud with your thumb.', 'Mina is faster than you. Much faster.'][(p.planted - 1) % 3] + `  (${p.planted}/${SPR.plantSteps})`, 2);
  if (p.planted >= SPR.plantSteps) say(vName('mayor'), ["That's the last row! Put your hands on your back and stretch. Oof.", 'They say you plant a wish with the rice. Whatever grows, you cut in autumn.'], vFace('mayor'), () =>
    choose('What do you want to grow in yourself this year?', Object.values(HOPES), i => {
      const hope = Object.keys(HOPES)[i]; p.monaegiDone = true; p.hope = hope; const mine = seedStage() >= 3;
      say('Rice planting', ['(Everyone sits on the levee. Grandma Boksun unwraps rice cakes and makgeolli for the grown-ups, sikhye for Mina.)', '(The planted paddy shines. Rows of tiny green, all the way to the far levee.)',
        ...(mine ? ["Some of those seedlings came from your seedbed. You can't tell which. That's fine."] : []), `You planted "${HOPES[hope]}" with the rice. You'll see what grew in autumn.`], null, () => {
        G.log.riteNote = `Rice planting with the whole village. I planted "${HOPES[hope]}" with it.`;
        changeHeart(mine ? 6 : 5, 'The paddy is planted. Summer is close.'); requestWave(true);
      });
    }));
}
function trySamjit() {
  if (!samjitNow()) return false;
  const lines = ['You came! Sit, sit. The lid\'s hot already.'];
  if ((G.inv['Azalea'] || 0) >= SPR.azaleas) { remove('Azalea', SPR.azaleas); lines.push('And you picked azaleas! Look at that color. Press one into each pancake, like this.'); }
  else lines.push('No azaleas? Never mind, I picked plenty on the way up. Press one into each pancake, like this.');
  lines.push('(Little white rounds of rice dough sizzle on the upturned lid. A pink flower in the middle of each.)', 'He used to say the first one is for the mountain, the second for whoever you\'re with. ...Go on, eat.',
    '(Everyone eats with their fingers. Mina burns her tongue. The village head laughs too loud.)', "There's one left. Give it to someone, dear.");
  sfx('fire_whoosh', 0.4);
  say(vName('rosa'), lines, vFace('rosa'), () => {
    const ids = SPRING_CROWD.filter(id => villagerProgress(id).met); if (!ids.length) ids.push('rosa');
    choose('Who gets the last flower pancake?', ids.map(vName), i => {
      const to = ids[i]; const p = Sp(); p.samjitDone = true; p.hwajeonTo = to; p.hwajeonThanked = false; add('Azalea Hwajeon', 2);
      G.log.riteNote = `Samjitnal: azalea pancakes on the back hill. I gave the last one to ${vName(to)}.`;
      say(vName(to), [GIVE_LINE[to]], vFace(to), () => { changeHeart(4, 'Flower pancakes on the hill, shared.'); requestWave(true); });
    });
  });
  return true;
}
// ------------------------------------------------------------------ F-3a: autumn (AutumnState.cs, AutumnScenes.cs)
const AUT = { shower: 10, showerSteps: 4, pepperGift: 8, dryDays: 3, homes: 6, grave: 4, graveSteps: 5, song: 6, chuseok: 7, rice: 12, riceSteps: 5, salt: 19, saltSteps: 4, gimjang: 20, gimjangSteps: 5 };
const FILLING = { sesame: ['Sesame and honey', "Everybody wants sesame. That's why I made double. ...No, triple."], bean: ['Green beans', "Bean! Finally, someone on my side. The young ones pick them out and think I can't see."],
  chestnut: ['Chestnut', "Chestnut was his. He'd dig through the whole basket for one. ...You found it first try."] };
const HOPE_GROWN = { slow: 'In spring you planted "walking slowly". Look back at the row you cut. You were the last to finish, and nobody was waiting.',
  no: 'In spring you planted "saying no when I need to". You think of the letters from the city. It did grow. Quite tall, actually.',
  ask: 'In spring you planted "asking for help". Today you said "could you hold this end?" without even thinking about it.',
  play: 'In spring you planted "playing, just for fun". There\'s straw in your hair, and you know exactly whose fault it is. (Mina\'s. And yours.)' };
const YEAR_LETTER = { enough: 'You did enough this year.', rest: "If you're tired, sit down first.", call: "Don't stay alone. Go knock on a door." };
const GUEST_NAME = { minamom: "Mina's mom", minadad: "Mina's dad", daughter: "Mr. Dongsu's daughter", houseson: 'The son of the persimmon-tree house' };
const guestFace = (id, full) => `Villagers/${id}_${full ? 3 : 1}`;
function Au() { if (!G.story.autumn) G.story.autumn = { started: false, weeds: 0, cut: 0, salted: 0, stuffed: 0 }; return G.story.autumn; }
const isAutumn = () => S().season === 3;
const autOn = (d, from, until) => isAutumn() && sumDay() === d && G.hour >= from && G.hour < until;
const autForcedRain = day => isAutumn() && [AUT.grave, AUT.chuseok, AUT.shower, AUT.rice, AUT.salt, AUT.gimjang].includes(sumDay(day)) ? false : null;
const graveNow = () => autOn(AUT.grave, 9, 16) && !Au().graveDone, songNow = () => autOn(AUT.song, 17, 21) && !Au().songDone;
const guestsNow = () => autOn(AUT.chuseok, 10, 18), sonHere = () => autOn(AUT.chuseok, 14, 18), moonNow = () => autOn(AUT.chuseok, 18, 22) && !Au().moonDone;
const houseLit = () => autOn(AUT.chuseok, 17, 99), cutNow = () => autOn(AUT.rice, 9, 17) && !Au().riceDone;
const saltNow = () => autOn(AUT.salt, 10, 18) && !Au().saltDone, gimjangNow = () => autOn(AUT.gimjang, 10, 17) && !Au().gimjangDone;
const SONG_GUESTS = ['rosa', 'mina', 'myeong', 'hangyeol'];
const autAway = id => isAutumn() && villagerProgress(id).met && ((id === 'myeong' && shopClosed()) || graveNow() || moonNow() || (gatherNow() && G.hour >= 13) || cutNow() || saltNow() || gimjangNow() || (songNow() && SONG_GUESTS.includes(id)) || (id === 'mina' && guestsNow()) || (id === 'hangyeol' && sonHere()));
const GRAVE = [207.0, 1.9], PARENTS = [17.6, -6.4], DAUGHTER = [-2.45, 0.95], HOUSEA = VANCHOR('houseA', [16.6, -0.55]), HOUSE_LIT = [16.528, 1.728], GIMJANG = [4.6, -1.35], KJAR = [0.6, -2.25];
const GRAVE_CROWD = [[1.45, 0.1], [-1.05, 0.7], [-1.5, -0.9], [-2.3, -0.6], [2.0, -0.9], [-1.7, -1.7]], SONG_CROWD = [[1.3, 0.2], null, [-1.25, -0.1], [-1.95, 0.25], null, [2.05, 0]];
const MOON_CROWD = [[-1.1, -0.25], [1.9, -0.2], [-3.5, -0.3], [-1.9, -0.2], [3.1, 0.45], [4.2, -0.3]], MOON_GUESTS = [['minamom', -4.25, -0.2], ['minadad', -2.75, -0.2], ['daughter', 2.65, -0.35], ['houseson', 5.0, -0.2]];
const YARD_CROWD = [[1.75, 0.05], [-1.55, 0.85], [-1.55, -0.35], [0.75, 0.75], [-0.8, 0.8], [2.5, 0.5]], WEED_AT = [[-1.35, -0.1], [-0.6, -0.55], [0.35, -0.5], [1.05, -0.75], [-0.1, -1.1]];
const PLATE = { rosa: ['Persimmon', 2, "I steamed it, and you carried it all the way back to me. ...He used to do that. First plate to me, as if I hadn't been standing there. Here. Never send a plate home empty."],
  theo: ['Wood', 4, "...Warm. (He eats it standing up. Then he goes out back and stacks split logs on the plate, one by one, very neatly.)"],
  mina: ['Acorn', 3, "Rice cake delivery! Can I be the delivery person next year? Wait, wait, the plate! You can't have it back empty! ...These are my best ones."],
  myeong: ['Salt', 4, "Door to door with rice cake! I haven't seen that since the shops were all open. Hold on. No, it's not for sale. Did I say price? It's for the plate."],
  mayor: ['Soybeans', 3, "You should've told me! I'd have announced it! ...No. No, this is better, going round quietly. Beans, from my own field. Take them."],
  hangyeol: ['Potato', 2, "I'm always the one at the door with something. Nobody's ever come to mine. ...Someone on the route gave me these this morning. I've finally got something to put on a plate."] };
// ---- F-3c: chillies on the mat, the shower, new-rice tteok (rules in AutumnState.cs)
const MAT = [1.9, -1.45], MATS = [-1.5, -3.75], MATS_CROWD = [[0.95, 0.05], [-3.0, 0.3], [2.95, 0], [-3.75, 0], [-0.95, 0.05], [3.7, 0.2]];
const gatherNow = () => autOn(AUT.shower, 9, 15) && !Au().showerDone;
const villageMats = () => isAutumn() && !G.raining && G.hour >= 7 && G.hour < 19 && sumDay() >= 2 && (sumDay() < AUT.shower || (sumDay() === AUT.shower && !Au().showerDone && G.hour < 15));
const pepDry = () => Au().peppers > 0 && (Au().sun || 0) >= AUT.dryDays;
function takeInMat() { const a = Au(); if (!a.peppers || !a.matOut || pepDry()) return false; a.matOut = false; return true; }
function updateShower() {
  if (!isAutumn() || sumDay() !== AUT.shower) return; const want = G.hour >= 15 && G.hour < 17; if (want === !!G.raining) return; G.raining = want;
  if (!want) toast('The rain stops as suddenly as it came. Everything smells of wet dirt.', 3);
  else toast(takeInMat() ? 'A shower! ...Your chilies? Somebody who ran past your gate has already put them under the eaves.' : 'A shower! Right on time. That knee really is never wrong.', 4);
}
function useMat() {
  const a = Au(), have = G.inv['Red Pepper'] || 0;
  if (pepDry()) { const n = a.peppers / 2; a.peppers = 0; a.sun = 0; a.matOut = false; add('Gochugaru', n); sfx('harvest'); changeHeart(2, `You shake a pod and the seeds rattle. Stems off, a pass through the mill: ${n} gochugaru. You sneeze four times.`); return; }
  if (a.peppers && !a.matOut) { if (G.raining) { toast('Dry and safe under the eaves. They can wait for the sun.', 2.5); return; } a.matOut = true; sfx('plant'); toast('You spread the chilies out in the sun again.', 2.5); return; }
  if (a.peppers) { toast(`You turn them over one by one. The undersides are still soft. (${AUT.dryDays - (a.sun || 0)} more sunny day(s))`, 3); return; }
  if (have < 4) { toast('A straw mat, rolled up. It needs at least 4 Red Peppers.', 3); return; }
  if (G.raining) { toast('Not in this rain. Wait for a clear day.', 2.5); return; }
  let n = Math.min(have, 8); n -= n % 2; remove('Red Pepper', n); a.peppers = n; a.sun = 0; a.matOut = a.matUsed = true; sfx('plant');
  toast(`You roll out the mat and lay down ${n} chilies, none on top of another.`, 3);
  howTo('peppermat', "[#ffd84a]Drying chilies[/]\n\nThree sunny days on the mat, and they become gochugaru.\nIf it rains, somebody will put them under the eaves. That day doesn't count,\nand you spread them out again when the sun is back. Nothing is lost.\n\nYour own chili powder can go into this year's [#ffd84a]kimjang[/].");
}
function gatherMats() {
  if (!gatherNow()) { toast('Nobody knows whose is whose any more. Nobody minds.', 3); return; }
  if (!useEnergy(2)) return; const a = Au(); a.gathered = (a.gathered || 0) + 1; sfx('harvest'); doAction('harvest', MATS[0], MATS[1]);
  toast(['Lift the four corners and pour. They rustle like paper.', 'The wind turns cool all at once. Faster, faster.', "The last mat. You've each got a corner.", 'Two chilies got away. Mina is chasing them.'][(a.gathered - 1) % 4] + `  (${a.gathered}/${AUT.showerSteps})`, 2.2);
  if (a.gathered < AUT.showerSteps) return;
  a.showerDone = true; const mine = takeInMat(); if (G.hour < 15) { G.hour = 15; G.minute = 0; } G.raining = true; sfx('door_slide', 0.5);
  talkChain([[vName('mayor'), ["That's the last one! In, in, under the eaves! (The first drop lands on the back of your hand. Then all the others.)", "Three o'clock on the dot. What did I say? This knee."], vFace('mayor')],
    [vName('rosa'), ['(Everyone stands in a row, shoulder to shoulder, out of breath, watching the rain hit the empty yard.)', mine ? 'Yours? I took yours in on my way here. You were running to ours, so somebody had to run to yours.' : "You came running for chilies that weren't even yours. ...That's how it's done. That's all there is to it."], vFace('rosa')]], () => {
    report('rite', 'shower'); G.log.riteNote = 'We got the village chilies in one minute before the rain. We stood under the eaves and nobody was in a hurry.'; changeHeart(4, 'Not one chili got wet.'); });
}
const canSteam = () => isAutumn() && Au().riceDone && has('New Rice') && !has('New Rice Tteok') && (Au().tteokTo || []).length < AUT.homes;
function steamTteok() {
  const n = AUT.homes - (Au().tteokTo || []).length; remove('New Rice', 1); add('New Rice Tteok', n); sfx('water', 0.6);
  say(vName('rosa'), ["New rice! Rice, red bean, rice, red bean. Don't press it down. It has to breathe.", `(The lid comes off. ${n} plate(s).) The first steamer isn't for eating. It's for the neighbors. Hold a plate and knock.`], vFace('rosa'));
}
function bringTteok(v) {
  const a = Au(); a.tteokTo = a.tteokTo || []; if (selectedItem() !== 'New Rice Tteok' || a.tteokTo.includes(v.id)) return false;
  ask(v.name, '(Hand over a plate of new-rice tteok?)', vFace(v.id), () => {
    remove('New Rice Tteok', 1); a.tteokTo.push(v.id); const [it, n, line] = PLATE[v.id]; add(it, n); addKindness(1);
    say(v.name, [line, `[#9dff9d]On the plate:[/] ${it} x${n}   (${a.tteokTo.length}/${AUT.homes})`], vFace(v.id), () => {
      report('rite', 'tteok'); changeHeart(1); if (a.tteokTo.length < AUT.homes) return;
      G.log.riteNote = 'I took new-rice tteok to every house. Six plates went out, six came back, and not one was empty.'; changeHeart(4, 'Six plates went out. Six came back. Not one was empty.'); });
  }, null, 'Hand it over', 'Not now');
  return true;
}
function autumnBegin(day) { if (isAutumn() && !Au().started) { Au().started = true; G.story.seasonStart = day; } }
function autumnMorning(newDay) {
  if (!isAutumn() || !Au().started) return null;
  const a = Au(), d = sumDay(newDay), L = [];
  if (d > AUT.grave && !a.graveDone) { a.graveDone = true; add('Persimmon', 1); L.push('The path to the grave has been cut. Someone left a persimmon on your step: "He says hello. - Boksun"'); }
  if (d > AUT.song && !a.songDone) { a.songDone = true; add('Songpyeon', 2); L.push('A covered plate waits on your porch: songpyeon, some pretty, some not. "Guess which are mine! - Mina"'); }
  if (d === AUT.chuseok + 1) L.push(a.sawLetter ? 'The persimmon-tree house is dark again. The key hangs in the village hall now, with a name on it.' : 'Last night a light was on in the persimmon-tree house. The son came. Hangyeol gave him the letter, and he left the key with the village head.');
  if (d > AUT.chuseok) { a.letterGiven = true; unlock('letter_given'); }
  if (d === AUT.pepperGift && !a.matUsed) { add('Red Pepper', 4); L.push('A basket of red chilies sits by your rolled-up mat. "No room left to dry these at mine. Your yard gets good sun. - Boksun"'); }   // F-3c
  if (d > AUT.shower && !a.showerDone) { a.showerDone = true; L.push("Yesterday's shower didn't catch a single chili. They say the village head ran the whole way in his slippers."); }
  if (d > AUT.rice && !a.riceDone) { a.riceDone = true; add('New Rice', 1); L.push('The rice is in. The neighbors left your share by the gate: a small sack, still smelling of sun.'); }
  if (d > AUT.salt && !a.saltDone) { a.saltDone = a.saltMissed = true; L.push("In the night somebody turned the cabbages in your yard. They're salted and ready."); }
  if (d > AUT.gimjang && !a.gimjangDone) { a.gimjangDone = true; add('Kimchi', 2); L.push('A kimchi jar has been buried by your wall. Beside it, a blank sheet under a stone: "For next year\'s you. Write it when you like."'); }
  return L.length ? L.join('\n') : null;
}
function autumnBroadcast(day) {
  if (!isAutumn()) return null;
  const d = sumDay(day), a = Au(), kd = (G.story.seasonStart || 1) + 19;
  return { 2: "It's chili-drying weather. Three sunny days on the mat, that's all it takes. Cabbage seedlings are in at Happy Mart too, if you want your own for kimjang.",
    10: 'A shower is coming at three this afternoon. My knee says so, and my knee is never wrong. The chilies are still out in the village yard! Everybody come and help before three.',
    13: "The new rice is in. In the old days we'd steam the first of it and send a plate to every house. The steamer at the mill is free, I hear.", 3: 'Tomorrow we cut the grass on the grave path, up the back hill. Bring a sickle if you have one. If not, bring your hands.', 4: !a.graveDone && 'Grass-cutting on the back hill today, by the big old tree. It goes quicker with company.',
    5: 'Chuseok is the day after tomorrow. Tomorrow evening we shape songpyeon at the mill. Lopsided ones welcome.', 6: !a.songDone && 'Songpyeon at the mill this evening. Grandma Boksun has been picking pine needles since dawn.',
    7: 'Happy Chuseok! The morning bus came in full. Full, I tell you! Moon-viewing under the zelkova tonight.', 11: 'Tomorrow we cut the rice. The same paddy you all planted.', 12: !a.riceDone && 'Rice harvest today! Everyone to the big paddy.',
    17: `Kimjang is in three days (day ${kd}). This year it's at the house by the big jars. Yes, your yard again. It's the nicest one.`, 19: !a.saltDone && 'Today we salt the cabbages, in that same yard. Rubber boots, please.',
    20: !a.gimjangDone && "Kimjang today! Red gloves on. There'll be boiled pork, so nobody skip lunch to come early.", 21: "That's the year's work done, everyone. Thank you. I mean it. Thank you." }[d] || null;
}
function talkChain(steps, done) { const [s, ...rest] = steps; say(s[0], s[1], s[2], () => rest.length ? talkChain(rest, done) : done()); }
function doGrave() {
  if (!graveNow()) { toast(Au().graveDone ? 'The grass is short and even. From here you can see the whole village.' : 'An old grave, overgrown. Someone set a flat stone in front of it, carefully, a long time ago.', 3.5); return; }
  if (!useEnergy(2)) return; const a = Au(); a.weeds++; sfx('harvest');
  toast(['You take a handful and cut low. The smell of green comes up all at once.', 'A grasshopper leaves in a hurry. Sorry.', 'Mr. Dongsu fixes your grip without a word.'][(a.weeds - 1) % 3] + `  (${a.weeds}/${AUT.graveSteps})`, 2.2);
  if (a.weeds < AUT.graveSteps) return;
  a.graveDone = true;
  talkChain([[vName('rosa'), ["(She sets down a cup and one persimmon, and pats the grass flat with her palm, the way you'd smooth a blanket.)", 'There. Now you can see out again. You always complained about the view.',
    "This is the one I told you about. The one who turns the mill with me. ...See? I'm not by myself."], vFace('rosa')],
    [vName('theo'), ['(Mr. Dongsu has already started on the next grave over. Nobody knows whose it is. He cuts it just as carefully.)'], vFace('theo')]], () => {
    passTime(60); report('rite', 'grave'); G.log.riteNote = 'We cut the grass on the back hill. Grandma Boksun introduced me to her husband.'; changeHeart(4, 'The path to the grave is clear.'); requestWave(false); });
}
function doSong() {
  say(vName('rosa'), ['Wash your hands and sit. A pinch of dough, press a hole with your thumb, fill it, close it.', "(Mina is making a snail. Hangyeol's come out all exactly the same size. Mrs. Myeongsuk keeps eating the filling.)"], vFace('rosa'), () =>
    choose('What will you put inside?', Object.values(FILLING).map(f => f[0]), i => {
      const id = Object.keys(FILLING)[i]; Au().songDone = true; Au().filling = id; sfx('plant');
      talkChain([[vName('rosa'), [FILLING[id][1]], vFace('rosa')], ['Songpyeon', ['(Yours is supposed to be a half moon. It looks more like an ear. Nobody says so. Then Mina says so.)', '(Everyone laughs, you too. The lid comes off the steamer and the whole mill smells of pine.)'], null]], () => {
        passTime(60); add('Songpyeon', 4); G.log.riteNote = 'We shaped songpyeon at the mill. Mine looked like ears. They tasted right.'; changeHeart(3, 'You made something lopsided, and it was fine.'); });
    }));
}
function meetParents() {
  if (Au().metParents) { say(GUEST_NAME.minamom, ["We'll be under the big tree tonight. She's already picked where everybody sits."], guestFace('minamom')); return; }
  Au().metParents = true;
  talkChain([[vName('mina'), ['They came! They BOTH came! On the first bus! Look, this is my mom and this is my dad!'], vFace('mina')],
    [GUEST_NAME.minamom, ["So you're the one from the letters. She writes about you more than about school.", "There's a new pencil mark on the door since the summer. We stood in front of it for quite a while."], guestFace('minamom')],
    [GUEST_NAME.minadad, ["I've still got my work phone on. ...No. You know what? (He holds the button down until the screen goes black.)"], guestFace('minadad')]], () => changeHeart(2, 'Mina is holding two hands at once.'));
}
function meetDaughter() {
  if (Au().metDaughter) { say(GUEST_NAME.daughter, ["He's inside looking for the good cups. He's been looking for twenty minutes. I'm letting him."], guestFace('daughter')); return; }
  Au().metDaughter = true;
  talkChain([[GUEST_NAME.daughter, ["Oh, hello. You must be the one who helped him write. I could tell. He's never used a comma in his life.",
    'I said "I\'m thinking of coming" because I was scared he\'d say "suit yourself". He said "suit yourself". Then he swept the whole street.'], guestFace('daughter')],
    [vName('theo'), ['...It was dusty.'], vFace('theo')]], () => changeHeart(2, 'The hardware store street is very clean today.'));
}
function houseLetter() {
  if (Au().letterGiven) { say(GUEST_NAME.houseson, ["I think I'll light the stove tonight. Just to see if it still draws."], guestFace('houseson')); return; }
  talkChain([[GUEST_NAME.houseson, ["I only meant to look from the road. It's been eleven years. The tree's got so big."], guestFace('houseson')],
    [vName('hangyeol'), [unlocked('letter_kept') ? '(Hangyeol takes the envelope out of the bag with both hands. It has been in the inside pocket all this time.)' : '(Hangyeol takes an envelope out of the bag with both hands. "Addressee unknown", stamped three times.)', "This came back to us. It's yours. I'm sorry it's late."], vFace('hangyeol')],
    ['The letter', ['"The persimmons came in heavy this year. You needn\'t come if you\'re busy. I\'ve left the ones at the very top, the way you like. - Mother"', '(He reads it, folds it, and looks up at the top of the tree for a long time. There are still persimmons there.)'], null],
    [GUEST_NAME.houseson, ["...There's a bus at six. I think I'll miss it."], guestFace('houseson')]], () => {
    Au().letterGiven = Au().sawLetter = true; unlock('letter_given'); G.log.riteNote = 'The letter Hangyeol kept reached the persimmon-tree house. Eleven years late, and just in time.'; changeHeart(4, 'A letter arrived.'); });
}
function moonLines() {
  const L = [], r = Rt(), h = Sp().hope;
  if (r.wish) L.push(`(In winter you tied a paper to the moon house: "${WISH[r.wish][0]}".)`);
  if (h) L.push(`(In spring you planted: "${HOPES[h]}".)`);
  if (Su().washed) L.push(`(On Dano you let the creek take: "${WASH[Su().washed]}".)`);
  if (Su().dyeWish) L.push(`(And on your fingertips, still: "${DYE_WISH[Su().dyeWish]}".)`);
  L.push(L.length ? "(You were going to make a wish. But you've asked for plenty this year. Tonight you just say thank you.)" : "(You try to think of something to ask for. Nothing comes. You're a little surprised.)");
  return L;
}
function doMoon() {
  sitTalk([TREE_AT[0] + 0.3, TREE_AT[1] - 0.35], vName('mayor'), ['Shove over, make room, make room! I can\'t remember when this bench was last full.', '(It comes up behind the hill, bigger than you expected. The talking stops all by itself.)'], vFace('mayor'), 0, () => {
    panel = { kind: 'view', layers: ['chuseok_moon'], caption: '[#ffd84a]The harvest moon[/]   One more window is lit than in winter.', onClose: () =>
      talkChain([['Chuseok', moonLines(), null], [vName('mina'), ['(Mina is asleep across two laps. Nobody moves, so as not to wake her.)'], vFace('mina')]], () => {
        Au().moonDone = Au().letterGiven = true; report('rite', 'moon'); unlock('letter_given'); passTime(60); G.log.rested = true; G.log.riteNote = "Chuseok. We watched the moon, all of us squeezed onto one bench. I couldn't think of anything to wish for.";
        changeHeart(5, 'The bench was full.'); requestWave(true); }) };
  });
}
function cutRice() {
  if (!useEnergy(2)) return; const a = Au(); a.cut++; sfx('harvest');
  toast(['Grab, pull, cut. The stalks give with a crisp little sound.', 'Twist a few straws, wrap them round, tuck the end in. A sheaf.', 'Down the row somebody starts singing. Somebody else knows the second verse.'][(a.cut - 1) % 3] + `  (${a.cut}/${AUT.riceSteps})`, 2.2);
  if (a.cut < AUT.riceSteps) return;
  a.riceDone = true;
  talkChain([[vName('mayor'), ["That's the last sheaf! Look at it. We put that in with our own hands, and stood it up when it fell.", "Didn't I tell you? What you plant in spring, you cut in autumn."], vFace('mayor')],
    ['Rice harvest', [HOPE_GROWN[Sp().hope] || "You weren't here when it was planted, or you've forgotten what you wished. It grew anyway.", "(Everyone eats on the levee: rice, soup, somebody's radish kimchi. The paddy looks very wide with nothing standing in it.)"], null]], () => {
    passTime(60); G.hunger = 100; G.log.meals++; add('New Rice', 3); report('rite', 'rice_cut'); G.log.riteNote = "We cut the rice we planted in spring. My arms ache. It's a good ache."; changeHeart(5, 'What you planted came in.'); requestWave(true); });
}
function saltCabbage() {
  if (!useEnergy(2)) return; const a = Au(); a.salted++; sfx('water', 0.6);
  toast(['Split it halfway, then pull it apart with your hands. It opens like a book.', 'Dip it in the brine. Salt between the leaves, more at the thick end.'][(a.salted - 1) % 2] + `  (${a.salted}/${AUT.saltSteps})`, 2.2);
  if (a.salted < AUT.saltSteps) return;
  a.saltDone = true; const mine = Math.min(G.inv['Napa Cabbage'] || 0, 4); if (mine) { remove('Napa Cabbage', mine); a.myCabbage = mine; }   // F-3c
  say(vName('rosa'), [...(mine ? [`(You add your own: ${mine} from the field. She raps one with a knuckle and listens.) Hear that? Full to the middle. You grew this?`] : []), "Now leave them be. They have to lie down in the salt all night before they'll bend. You can't rush a cabbage.", "(Mrs. Myeongsuk says she'll come by at midnight to turn them. The village head says he will. In the end everyone comes.)"], vFace('rosa'), () => {
    passTime(60); G.log.riteNote = 'My yard is full of salted cabbages. Tomorrow is kimjang.'; changeHeart(2, 'The cabbages are resting. So can you.'); });
}
function stuffCabbage() {
  const a = Au(); if (a.stuffed < AUT.gimjangSteps) { if (!useEnergy(2)) return; a.stuffed++; } sfx('plant');
  toast(["Lift a leaf, paint it red, lift the next one. Don't skip the ones nobody sees.", 'Your nose itches. Your gloves are bright red. Mina scratches it for you.', 'Wrap the last big leaf round like a blanket. One done.'][(a.stuffed - 1) % 3] + `  (${a.stuffed}/${AUT.gimjangSteps})`, 2.2);
  if (a.stuffed < AUT.gimjangSteps) return;
  sfx('eat'); if (has('Gochugaru')) { remove('Gochugaru', 1); a.myPowder = true; }   // F-3c
  talkChain([[vName('myeong'), ['(Mrs. Myeongsuk tears off a yellow inner leaf, wraps it round a slice of hot pork, and puts it in your mouth before you can say anything.)',
    ...(a.saltMissed ? ['("These are the ones we turned for you at midnight," she says. "You were snoring.")'] : []), ...(a.myPowder ? ["This is your chili, isn't it? I can tell. It's got sun in it."] : []), "Good? Of course it's good. It's got everybody's hands in it."], vFace('myeong')],
    [vName('rosa'), ["One more thing before we bury the jar. We all do it. You write a line to next year's you, and it stays in the ground with the kimchi.",
      "Next kimjang, you dig them both up. One's always sourer than you remember. It isn't always the kimchi."], vFace('rosa')]], () => writeYearLetter(false));
}
function writeYearLetter(alone) {
  choose("One line to next year's you.", Object.values(YEAR_LETTER), i => {
    const a = Au(), id = Object.keys(YEAR_LETTER)[i], t = YEAR_LETTER[id]; a.gimjangDone = true; a.letter = id; a.letterDay = G.day; sfx('jar_lid');
    say('The kimjang jar', [`("${t}" You fold it small and slide it under the flat stone.)`, alone ? '(You press the stone down. Your own handwriting, waiting for you.)' : '(Everyone tramps the dirt down round the jar. Then they all go quiet and look at it, as if it might say something.)'], null, () => {
      if (!alone) { passTime(60); G.hunger = 100; G.log.meals++; add('Kimchi', 4 + (a.myCabbage ? 1 : 0) + (a.myPowder ? 1 : 0)); report('rite', 'gimjang'); }
      G.log.riteNote = alone ? `I wrote to next year's me: "${t}"` : `Kimjang in my own yard. I buried a line for next year's me: "${t}"`;
      changeHeart(alone ? 3 : 6, alone ? 'Something is waiting for you next year.' : 'The year is in the jar.'); requestWave(!alone); });
  });
}
function useKimchiJar() {
  if (Au().letter) toast("Under the stone there's a line for next year's you. You leave it alone.", 3);
  else say('The kimjang jar', ['(You lift the stone. The sheet is still blank, and somebody has left a pencil stub with it.)'], null, () => writeYearLetter(true));
}
function autumnSpot() {
  if (G.scene === 'forest' && near(GRAVE[0], GRAVE[1], 1.7)) return [graveNow() ? `[E] Cut the grass (${Au().weeds}/${AUT.graveSteps})` : '[E] Look at the grave', doGrave];
  if (G.scene === 'farm' && Au().gimjangDone && near(KJAR[0], KJAR[1] + 0.4, 1.1)) return [Au().letter ? '[E] Look at the kimjang jar' : "[E] Write to next year's you", useKimchiJar];
  if (!isAutumn()) return null;
  if (G.scene === 'farm') {
    if (cutNow() && near(PLANT_AT[0], PLANT_AT[1], 1.5)) return [`[E] Cut a sheaf (${Au().cut}/${AUT.riceSteps})`, cutRice];
    if (saltNow() && near(GIMJANG[0], GIMJANG[1], 1.5)) return [`[E] Salt a cabbage (${Au().salted}/${AUT.saltSteps})`, saltCabbage];
    if (gimjangNow() && near(GIMJANG[0], GIMJANG[1], 1.5)) return [`[E] Stuff a cabbage (${Au().stuffed}/${AUT.gimjangSteps})`, stuffCabbage];
  }
  if (G.scene === 'farm' && near(MAT[0], MAT[1] + 0.4, 1.3) && Math.hypot(G.px - MAT[0], G.py - MAT[1] - 0.4) < Math.hypot(G.px - AGUNGI[0], G.py - AGUNGI[1] - 0.4)) { const a = Au(); return [pepDry() ? '[E] Gather the dried chilies' : a.peppers ? a.matOut ? `[E] Turn the chilies (${a.sun || 0}/${AUT.dryDays})` : '[E] Spread the chilies again' : '[E] Spread chilies to dry (4 Red Pepper)', useMat]; }   // F-3c
  if (G.scene !== 'market') return null;
  if (!roomAt(G.px, G.py) && villageMats() && near(MATS[0], MATS[1], 1.5) && !VILLAGERS.some(v => vIn(v) && near(...vPos(v), 1.0))) return [gatherNow() ? `[E] Bring in the chilies (${Au().gathered || 0}/${AUT.showerSteps})` : '[E] Look at the chilies', gatherMats];
  if (songNow() && near(POT_AT[0], POT_AT[1], 1.5)) return ['[E] Shape songpyeon', doSong];
  if (roomAt(G.px, G.py)) return null;
  if (guestsNow() && near(PARENTS[0], PARENTS[1], 1.5)) return ['[E] Say hello', meetParents];
  if (guestsNow() && near(DAUGHTER[0], DAUGHTER[1], 0.9)) return ['[E] Say hello', meetDaughter];
  if (sonHere() && near(HOUSEA[0], HOUSEA[1], 1.2)) return ['[E] Go closer', houseLetter];
  if (moonNow() && near(TREE_AT[0], TREE_AT[1], 1.3)) return ['[E] Sit down and wait for the moon', doMoon];
  return null;
}
function autumnDraws(c, draws) {
  const put = (key, at, z) => draws.push([z ?? at[1], () => sprite(c, 'World/' + key, at[0], at[1], 1, 'bottom')]);
  const who = (key, at, off) => draws.push([at[1] + off[1], () => sprite(c, key, at[0] + off[0], at[1] + off[1] + 0.45)]);
  const crowd = (at, offs, face) => [...SPRING_CROWD, 'hangyeol'].forEach((id, i) => { if (offs[i] && villagerProgress(id).met) who(face(id), at, offs[i]); });
  if (G.scene === 'forest') {
    put(Au().graveDone ? 'grave_clean' : F().treeAwake ? 'grave_weedy' : 'grave_weedy_gray', GRAVE);
    if (graveNow()) { WEED_AT.forEach((w, i) => { if (i >= Au().weeds) put('grave_weeds', [GRAVE[0] + w[0], GRAVE[1] + w[1]]); }); crowd(GRAVE, GRAVE_CROWD, vFace); }
  }
  if (G.scene === 'farm' && Au().gimjangDone) put('kimchi_jar', KJAR);
  if (!isAutumn()) return;
  if (G.scene === 'farm') {
    if (cutNow()) { for (let i = 0; i < AUT.riceSteps; i++) put(i < Au().cut ? 'rice_sheaf' : 'rice_ripe', [PLANT_AT[0] - 1.6 + i * 0.8, PLANT_AT[1] - 1.2]); crowd(PLANT_AT, RICE_AT, vFace); }
    if (saltNow()) { put('gimjang_salt', GIMJANG); crowd(GIMJANG, YARD_CROWD, vFace); }
    if (gimjangNow()) { put('gimjang_table', GIMJANG); crowd(GIMJANG, YARD_CROWD, id => id === 'theo' || id === 'mayor' ? vFace(id) : vSit(id)); }
  }
  if (G.scene === 'farm') { const a = Au(); put(!a.peppers ? 'pepper_mat' : !a.matOut ? 'pepper_basket' : (a.sun || 0) >= AUT.dryDays - 1 ? 'pepper_mat_1' : 'pepper_mat_0', MAT, a.peppers && a.matOut ? 99 : undefined); }   // F-3c
  if (G.scene !== 'market') return;
  if (villageMats()) { for (let i = 0; i < 3; i++) { const inn = i < (Au().gathered || 0); put(inn ? 'pepper_basket' : i === 1 ? 'village_mat_1' : 'village_mat_0', [MATS[0] - 1.9 + i * 1.9, MATS[1]], inn ? undefined : 99); } if (gatherNow() && G.hour >= 13) crowd(MATS, MATS_CROWD, vFace); }
  if (songNow()) { put('songpyeon_tray', POT_AT); crowd(POT_AT, SONG_CROWD, vFace); }
  if (guestsNow()) { who(guestFace('minamom'), PARENTS, [-0.75, 0]); who(vFace('mina'), PARENTS, [0, -0.15]); who(guestFace('minadad'), PARENTS, [0.75, 0]); who(guestFace('daughter'), DAUGHTER, [0, 0]); }
  if (sonHere()) { who(guestFace('houseson'), HOUSEA, [0.15, 0.25]); if (villagerProgress('hangyeol').met) who(vFace('hangyeol'), HOUSEA, [1.0, -0.55]); }
  if (houseLit()) put('housea_lit', HOUSE_LIT, 90);
  if (moonNow()) { crowd(TREE_AT, MOON_CROWD, id => id === 'mayor' ? vSit(id) : vFace(id)); MOON_GUESTS.forEach(([id, x, y]) => who(guestFace(id, true), TREE_AT, [x, y])); }
}
function paddyOverlay() { if (isAutumn() && Au().riceDone) return 'World/paddy_cut'; if (!isSpring()) return null; const p = Sp(); return p.monaegiDone ? 'World/paddy_planted' : p.watered ? 'World/paddy_flooded' : null; }
// ------------------------------------------------------------------ F-2a: summer (SummerState.cs, SummerScenes.cs)
const SUMR = { notice: 3, dano: 5, rainFrom: 8, rainUntil: 12, rice: 13, riceSteps: 5, bloom: 9, petals: 14, dye: 15, boknal: 18 };
const DYE_WISH = { someone: 'let me see someone I miss', sleep: 'let me sleep well at night', stay: 'let me still be here next summer' }, DYE_GUESTS = ['theo', 'mina', 'myeong', 'hangyeol'];
const WASH = { blame: 'blaming myself', compare: 'comparing myself to others', hurry: 'always being in a hurry' };
const REST_LINE = { blame: "You washed the blame out of your hair, remember? So don't go blaming yourself for sitting down.", compare: "Look at the creek. It isn't racing the one in the next village.",
  hurry: "The hurry's gone down the creek by now. Halfway to the sea. Let it go on ahead." };
const EAVES_LINE = ['(Rain drips off the eaves in a line of little holes in the dirt.)', '(You listen. The roof, the jars, the leaves: each one has its own sound.)', '(A frog sits under the eaves too. Neither of you says anything.)',
  "(In the city, rain meant wet socks and late trains. Here it's only rain.)", "(There's nothing to do. You keep checking. There's really nothing to do.)"];
const PANCAKE_LINE = { theo: "Can't light the forge in this damp. ...Give me the crispy edge.", mina: 'Listen! The pancake sounds JUST like the rain!', myeong: 'No customers in this rain. I put up a sign: "Gone for pancakes."',
  mayor: 'I came to check for leaks. ...Officially. Is there soy sauce?', rosa: 'Just us today. He used to eat three on a day like this and say he was full after one.' };
function Su() { if (!G.story.summer) G.story.summer = { changpo: false, danoDone: false, washed: null, eavesDay: -1, pancakeDay: -1, pancakes: 0, raised: 0, riceDone: false, boknalDone: false }; return G.story.summer; }
const isSummer = () => S().season === 2;
const sumDay = (d = G.day) => d - (G.story.seasonStart || 1) + 1;
const sumForcedRain = day => { if (!isSummer()) return null; const d = sumDay(day); return d >= SUMR.rainFrom && d <= SUMR.rainUntil ? true : d === SUMR.dano || d === SUMR.rice || d === SUMR.dye || d === SUMR.boknal ? false : null; };
const monsoon = () => isSummer() && sumDay() >= SUMR.rainFrom && sumDay() <= SUMR.rainUntil;
const changpoNow = () => isSummer() && !Su().changpo && !Su().danoDone && sumDay() >= SUMR.notice && sumDay() <= SUMR.dano;
const danoNow = () => isSummer() && sumDay() === SUMR.dano && !Su().danoDone && G.hour >= 10 && G.hour < 16;
const pancakeNow = () => monsoon() && G.hour >= 12 && G.hour < 18;
const riceNow = () => isSummer() && sumDay() === SUMR.rice && !Su().riceDone && G.hour >= 8 && G.hour < 17;
const boknalNow = () => isSummer() && sumDay() === SUMR.boknal && !Su().boknalDone && G.hour >= 11 && G.hour < 17;
const balsamNow = () => isSummer(), canPetals = () => isSummer() && !Su().petals && !Su().dyeDay && sumDay() >= SUMR.petals && sumDay() <= SUMR.dye, canDyeAlone = () => isSummer() && Su().dyeMissed && !Su().dyeDay;
const dyeNow = () => isSummer() && sumDay() === SUMR.dye && !Su().dyeDay && G.hour >= 18 && G.hour < 22;
const eavesNow = () => isSummer() && G.raining && Su().eavesDay !== G.day;
const rainGuest = () => { const id = monsoon() ? ['theo', 'mina', 'myeong', 'mayor', null][sumDay() - SUMR.rainFrom] : null; return id && villagerProgress(id).met ? id : null; };
const sumAway = id => isSummer() && villagerProgress(id).met && (danoNow() || riceNow() || boknalNow() || (pancakeNow() && rainGuest() === id) || (dyeNow() && DYE_GUESTS.includes(id))) || autAway(id) || (partyNow() && villagerProgress(id).met) || w2Away(id);
const EAVES = [COTTAGE[0] + 1.55, COTTAGE[1] - 0.25], CHANGPO = [259.0, -0.7], BALSAM = [4.6, -2.3], DYE_AT = [-2.0, -1.65], TREE_AT = VANCHOR('tree', [11.6, -7.35]), CREEK_AT = VANCHOR('laundry', [9.2, -8.7]);
const DANO_AT = [[1.6, -0.1], [-1.9, 0], [-1.0, -0.2], [-2.8, 0], [3.1, 0.45], [-3.7, 0.05]], RICE_AT = [[-3.95, 0.1], [-3.25, 0.2], [2.2, 0.15], [3.3, 0.05], [4.4, 0.1], [-4.65, 0]], CREEK_SEATS = [[1.8, -0.5], [-2.5, -0.5], [-1.7, -0.5], [2.6, -0.5], [3.5, -0.5], [4.4, -0.5]];
const vSit = id => `Villagers/${id}_sit_${vStage(VILLAGERS.find(v => v.id === id))}`;
const passTime = min => { const m = G.hour * 60 + Math.floor(G.minute) + min; if (m < 24 * 60) { G.hour = Math.floor(m / 60); G.minute = m % 60; } };
function sitTalk(seat, name, lines, face, min, done) {
  const stood = [G.px, G.py]; [G.px, G.py] = seat; G.sitting = true;
  say(name, lines, face, () => { G.sitting = false; [G.px, G.py] = stood; if (min) passTime(min); done(); });
}
function summerMorning(newDay) {
  if (!isSummer()) return null;
  const p = Su(), d = sumDay(newDay); let line = null;
  if (d > SUMR.rice && !p.riceDone) { p.riceDone = true; line = 'The neighbors stood the fallen rice back up. "Many hands," says the note on your gate.'; }
  if (d > SUMR.dye && !p.dyeDay && !p.dyeMissed) { p.dyeMissed = true; line = 'A little bundle hangs on your gate: crushed petals, leaves, thread. "You can do it by yourself too! By the balsam. Hold the thread with your teeth. - Mina"'; }
  if (d > SUMR.boknal && !p.boknalDone) { p.boknalDone = true; line = 'Boknal went by. Someone left a jar of misugaru on your step: "Rest a little too."'; }
  return line;
}
const nailMorning = day => Su().dyeDay && day === Su().dyeDay + 1 ? (Su().dyeDeep ? 'You untie the threads. Ten fingernails, deep red like the inside of a flower.' : 'You untie the threads. Ten fingernails, a soft orange, like the sky just after sunset.') : null;
function nailText() {
  const p = Su(); if (!p.dyeDay) return null; const n = G.day - p.dyeDay;
  return (n <= 0 ? 'Wrapped in leaves and thread tonight.' : n <= 9 ? 'The balsam color is bright.' : n <= 20 ? 'The color has grown halfway up. A red half moon.' : 'Only a thin red crescent is left at the tips. Holding on.') + ' Until the first snow: ' + DYE_WISH[p.dyeWish];
}
// what you missed, someone took a picture of
function sharedPhotos() {
  let any = false;
  if (w2On()) for (const [m, id] of [[W2().snowMissed, 'snow2'], [W2().dongjiMissed, 'dongji2']]) if (m && !S().photos.includes(PHOTOS.find(p => p.arg === id).id)) { report('rite', id); any = true; }   // F-4b
  if (S().season < 2) return any; const d = S().season > 2 ? 99 : sumDay();
  for (const [day, id] of [[SUMR.dano, 'dano'], [SUMR.rainUntil, 'pancake'], [SUMR.rice, 'rice_up'], [SUMR.dye, 'bongsunga'], [SUMR.boknal, 'boknal']])
    if (d > day && !S().photos.includes(PHOTOS.find(p => p.evt === 'rite' && p.arg === id).id)) { report('rite', id); any = true; }
  if (isAutumn() && Au().started) for (const [day, id] of [[AUT.grave, 'grave'], [AUT.chuseok, 'moon'], [AUT.shower, 'shower'], [AUT.rice, 'rice_cut'], [AUT.gimjang, 'tteok'], [AUT.gimjang, 'gimjang']])   // F-3c
    if (sumDay() > day && !S().photos.includes(PHOTOS.find(p => p.evt === 'rite' && p.arg === id).id)) { report('rite', id); any = true; }
  return any;
}
function doDye() {
  sitTalk([DYE_AT[0] + 0.35, DYE_AT[1] + 0.1], vName('myeong'), [Su().petals ? 'Look at all these petals! This will come out a proper red.' : "Mina picked a handful on the way in. It's plenty.",
    'A pinch of alum, and pound. My mother used salt. Every house does it differently.'], vFace('myeong'), 0, () =>
    say(vName('mina'), ["Give me your hand! Leaf around, thread around. Doesn't hurt, right?", '(Mr. Dongsu says "not for me" and then, looking somewhere else, holds out one little finger.)',
      '(Hangyeol turns a wrapped hand in the lamplight. "People will see it every time I hand them a letter. ...I like that.")', "If the color lasts until the first snow, your wish comes true! What's yours?"], vFace('mina'), () => dyeWish(false)));
}
function dyeAlone() {
  say('Balsam', ["(You sit by the wall and open Mina's bundle. Petals on the nail, leaf around, thread between your teeth.)", "(The left hand comes out neat. The right hand looks like ten little cabbages. Nobody's checking.)",
    '(They say if the color lasts until the first snow, a wish comes true.)'], null, () => dyeWish(true));
}
function dyeWish(alone) {
  const ids = Object.keys(DYE_WISH);
  choose('What will you wish for, until the first snow?', ids.map(k => DYE_WISH[k]), i => {
    const p = Su(); p.dyeDay = G.day; p.dyeWish = ids[i]; p.dyeDeep = !!p.petals; passTime(60);
    say('Balsam', ["(You don't say it out loud. That's the rule.)", "(Ten fingers in ten green hats. You can't do a single thing with these hands tonight. It's a relief.)"], null, () => {
      G.log.rested = true; G.log.riteNote = alone ? 'Dyed my nails with balsam, by myself under the wall. Now I wait for morning, and then for snow.' : 'Everyone came to my yard tonight. We dyed our nails with balsam and waited for it to set.';
      changeHeart(alone ? 3 : 4, alone ? 'Something small to look forward to.' : 'Your yard was full of people.'); requestWave(false); report('rite', 'bongsunga'); });
  });
}
function useBalsam() {
  if (canPetals()) { Su().petals = true; sfx('harvest'); toast('You pick a bowlful of petals and the greenest leaves. Your fingertips are already a little pink.', 3.5); }
  else if (canDyeAlone()) dyeAlone();
  else toast(sumDay() < SUMR.bloom ? 'Someone who lived here before you planted these. No flowers yet.' : 'Red, pink, red. Touch a seed pod and it jumps.', 3);
}
function summerBroadcast(day) {
  if (!isSummer()) return null;
  const d = sumDay(day), p = Su();
  if (d === 1) return 'We have a new mail carrier from today. Look for the red motorbike by the bus stop, and do say hello.';
  if (d === 2) return 'Cucumber seedlings are in at Happy Mart. Summer means oiji: an empty jar, four cucumbers, two salt and one good stone.';   // F-2c
  if (d === 3) return "Dano is the day after tomorrow. The sweet flag is tall by the reservoir. If you're down that way, cut an armful for the hair-washing water.";
  if (d === 4) return 'Dano tomorrow! Under the zelkova, from late morning. Bring a towel.';
  if (d === 5 && !p.danoDone) return 'Today is Dano. The sweet-flag water is warming under the zelkova.';
  if (d === 7) return 'The monsoon starts tomorrow. Five days of rain, they say. Leave the fields be and stay dry.';
  if (d === 8) return "It's the monsoon. Grandma Boksun is frying pancakes at the mill every afternoon till it stops.";
  if (d === 13 && !p.riceDone) return "The rain's stopped! Some of the rice got knocked down. Hands to the big paddy, please.";
  if (d === 14) return "Mina says the balsam under a certain wall is the prettiest in the village. The one by the big jars. Everybody's coming tomorrow evening to dye their nails, so if that's your wall, pick some petals.";
  if (d === 15 && !p.dyeDay) return 'Nail dyeing this evening, on the wooden bench in that yard. You know which yard. Yes, yours.';
  if (d === 16) return `Boknal, the dog days, is in two days (day ${(G.story.seasonStart || 1) + 17}). No work that day. That's an order.`;
  if (d === 17) return "Boknal tomorrow. We'll put our feet in the creek by the laundry stones.";
  if (d === 18 && !p.boknalDone) return "Boknal today! Put down whatever you're holding and come to the creek.";
  return null;
}
function doDano() {
  sfx('water', 0.7);
  say(vName('rosa'), [Su().changpo ? "You brought sweet flag! Smell that. The whole basin's gone green." : "Come here, there's plenty. I cut some sweet flag at dawn.",
    "Head down. Eyes shut. I've washed everybody's hair in this village at least once.", '(Warm water runs over your head. It smells like leaves after rain. Her hands are rough and careful.)',
    "They say bad luck washes off with it. Anything you'd like to send down the creek?"], vFace('rosa'), () => choose('What will you wash away?', Object.values(WASH), i => {
      const id = Object.keys(WASH)[i]; Su().danoDone = true; Su().washed = id; sfx('water', 0.5);
      say('Dano', ['(The basin is tipped into the creek. A few green leaves turn once and float off.)', `You let it go: ${WASH[id]}. It might come back. You can wash it again.`, '(Mina shakes her wet hair like a puppy. Everyone gets a second bath.)'], null, () => {
        G.log.riteNote = `Dano. Grandma Boksun washed my hair in sweet-flag water. I let go of ${WASH[id]}.`; changeHeart(4, 'Your head feels light.'); requestWave(true); report('rite', 'dano'); });
    }));
}
function sitEaves() {
  sitTalk([EAVES[0] - 0.15, EAVES[1] + 1.0], '', ['(You sit on the edge of the porch, just out of the rain.)', EAVES_LINE[G.day % 5]], null, 40, () => { Su().eavesDay = G.day; G.log.rested = true; changeHeart(1.5, 'You listened to the rain.'); });
}
function eatPancake() {
  if (Su().pancakeDay === G.day) { toast("You're full of pancake. Tomorrow, if it's still raining.", 2.5); return; }
  const who = rainGuest() || 'rosa'; sfx('fire_whoosh', 0.3);
  say(vName('rosa'), [Su().pancakes === 0 ? 'Rain like this, you have to fry something. Those are the rules.' : 'Here again? Good. I made the batter for you too.', '(The batter hits the iron and hisses. Outside, the rain hisses back.)'], vFace('rosa'), () =>
    say(vName(who), [PANCAKE_LINE[who]], vFace(who), () => { Su().pancakeDay = G.day; Su().pancakes++; sfx('eat'); report('rite', 'pancake'); G.hunger = Math.min(100, G.hunger + 30); changeHeart(2, 'Pancakes on a rainy day.'); }));
}
function raiseRice() {
  if (!useEnergy(2)) return; const p = Su(); p.raised++; sfx('plant');
  toast(['You lift it by the foot and press mud around it.', 'Four stalks, one wisp of straw. Not too tight.', 'It leans. You prop it up again. It stays.'][(p.raised - 1) % 3] + `  (${p.raised}/${SUMR.riceSteps})`, 2);
  if (p.raised >= SUMR.riceSteps) { p.riceDone = true; say(vName('mayor'), ["That's the lot. See, it wasn't broken. It was only lying down.", "Rice that's been knocked over once grows a thicker foot. Same with people, they say."], vFace('mayor'), () => {
    G.log.riteNote = 'The rain stopped. We stood the fallen rice back up, all of us in a row.'; changeHeart(4, 'The rice is standing again.'); requestWave(false); report('rite', 'rice_up'); }); }
}
function doBoknal() {
  sfx('water', 0.5);
  sitTalk([CREEK_AT[0], CREEK_AT[1] + 0.1], vName('rosa'), ["Shoes off. Feet in. ...Cold, isn't it? Good.", '(Someone hands you a bowl of misugaru with ice in it. It tastes like roasted grain and summer holidays.)',
    ...(Su().oijiMade ? ['(Someone has sliced the oiji you made. Crunch. It sounds cooler than the creek.)'] : []),
    '(Nobody talks for a while. A leaf goes by. Then another one.)', REST_LINE[Su().washed] || "Sitting down isn't laziness, dear. Even an ox lies down on Boknal."], vFace('rosa'), 0, () => {
    G.thirst = 100; G.log.drank = true; sfx('gulp', 0.7);
    ask('Boknal', 'The shade is cool and your eyes are heavy. Take a nap?', null, () => endBoknal(true), () => endBoknal(false), 'Nap', 'Just sit a while'); });
}
function endBoknal(nap) {
  Su().boknalDone = true; if (nap) G.energy = maxEnergy(); passTime(nap ? 120 : 40);
  say('Boknal', [nap ? "(You wake with a straw hat over your face. The shade has moved, and so has someone's fan, a little closer to you.)" : '(You sit until your toes are wrinkled. Nothing got done today. Nothing went wrong, either.)',
    'Early this evening, the wind smells a little different. The hottest part is over.'], null, () => {
    G.log.rested = true; G.log.riteNote = `Boknal. Feet in the creek, a bowl of misugaru, and ${nap ? 'a nap in the middle of the day' : 'nothing else at all'}.`; changeHeart(5, 'You rested, and nobody minded.'); requestWave(true); report('rite', 'boknal'); });
}
// where summer things can be used right now: [what the prompt says, what E does]
function summerSpot() {
  if (!isSummer()) return null;
  if (G.scene === 'lake' && changpoNow() && near(CHANGPO[0], CHANGPO[1], 1.3)) return ['[E] Cut some sweet flag', () => { Su().changpo = true; sfx('harvest'); toast('You cut an armful of sweet flag. Your hands smell green.', 3.5); }];
  if (G.scene === 'farm' && eavesNow() && near(EAVES[0], EAVES[1], 0.8)) return ['[E] Sit and listen to the rain', sitEaves];
  if (G.scene === 'farm' && dyeNow() && near(DYE_AT[0], DYE_AT[1], 1.3)) return ['[E] Sit down and dye your nails', doDye];
  if (G.scene === 'farm' && near(BALSAM[0], BALSAM[1] + 0.4, 1.3)) return [canPetals() ? '[E] Pick some petals' : canDyeAlone() ? "[E] Open Mina's bundle" : '[E] Look at the balsam', useBalsam];
  if (G.scene === 'farm' && riceNow() && near(PLANT_AT[0], PLANT_AT[1], 1.3)) return [`[E] Stand the fallen rice up (${Su().raised}/${SUMR.riceSteps})`, raiseRice];
  if (G.scene === 'market' && pancakeNow() && near(POT_AT[0], POT_AT[1] + 0.2, 1.4)) return ['[E] Have some pancake', eatPancake];
  if (G.scene === 'market' && !roomAt(G.px, G.py) && danoNow() && near(TREE_AT[0], TREE_AT[1], 1.3)) return ['[E] Wash your hair in sweet-flag water', doDano];
  if (G.scene === 'market' && !roomAt(G.px, G.py) && boknalNow() && near(CREEK_AT[0], CREEK_AT[1], 1.2)) return ['[E] Put your feet in the creek', doBoknal];
  return null;
}
function summerDraws(c, draws) {
  if (!isSummer()) return;
  const crowd = (at, offs, face) => [...SPRING_CROWD, 'hangyeol'].forEach((id, i) => { if (villagerProgress(id).met) draws.push([at[1] + offs[i][1], () => sprite(c, face(id), at[0] + offs[i][0], at[1] + offs[i][1] + 0.45)]); });
  if (G.scene === 'lake' && changpoNow()) draws.push([CHANGPO[1], () => sprite(c, 'World/changpo', CHANGPO[0], CHANGPO[1], 1, 'bottom')]);
  if (G.scene === 'farm') draws.push([BALSAM[1], () => sprite(c, 'World/balsam_' + (sumDay() >= SUMR.bloom ? 1 : 0), BALSAM[0], BALSAM[1], 1, 'bottom')]);   // F-2c
  if (G.scene === 'farm' && dyeNow()) {
    [['theo', -2.0, -0.2], ['mina', -0.35, -0.4], ['myeong', -1.15, -0.45], ['hangyeol', 1.15, -0.45]].forEach(([id, dx, dy]) => { if (villagerProgress(id).met) draws.push([DYE_AT[1] + dy, () => sprite(c, id === 'theo' ? vFace(id) : vSit(id), DYE_AT[0] + dx, DYE_AT[1] + dy + 0.45)]); });
    draws.push([DYE_AT[1] - 0.8, () => sprite(c, 'World/balsam_tray', DYE_AT[0], DYE_AT[1] - 0.8, 1, 'bottom')]);
  }
  if (G.scene === 'farm' && riceNow()) {
    for (let i = 0; i < SUMR.riceSteps; i++) draws.push([-996, () => sprite(c, i < Su().raised ? 'World/rice_up' : 'World/rice_down', PLANT_AT[0] - 1.6 + i * 0.8, PLANT_AT[1] - 1.2, 1, 'bottom')]);
    crowd(PLANT_AT, RICE_AT, vFace);
  }
  if (G.scene !== 'market') return;
  if (pancakeNow()) {
    draws.push([POT_AT[1], () => sprite(c, 'World/pancake_griddle', POT_AT[0], POT_AT[1], 1, 'bottom')]);
    const g = rainGuest(); if (g) draws.push([POT_AT[1] + 0.15, () => sprite(c, vFace(g), POT_AT[0] - 1.2, POT_AT[1] + 0.6)]);
  }
  if (danoNow()) { draws.push([TREE_AT[1] - 0.4, () => sprite(c, 'World/dano_basin', TREE_AT[0] + 0.5, TREE_AT[1] - 0.4, 1, 'bottom')]); crowd(TREE_AT, DANO_AT, id => id === 'mayor' ? vSit(id) : vFace(id)); }
  if (boknalNow()) { draws.push([CREEK_AT[1] + 0.4, () => sprite(c, 'World/boknal_tray', CREEK_AT[0] + 0.9, CREEK_AT[1] + 0.4, 1, 'bottom')]); crowd(CREEK_AT, CREEK_SEATS, vSit); }
}
// ------------------------------------------------------------------ W-1: the village tap beside the hall
const TAP = [4.6, -1.0];
function useTap() {
  sfx('tap_water', 0.8); sfx('gulp', 0.7);
  G.thirst = 100; G.log.drank = true; report('drink'); const cap = waterCap(), w = S().season === 0;
  if (cap) { G.water = cap; toast(w ? `You unwrap the cloth, drink the icy tap water and fill your can. (${G.water}/${cap})` : `You drink from the village tap and fill your can. (${G.water}/${cap})`); }
  else toast(w ? 'You unwrap the cloth and drink the icy tap water.' : 'You drink cool water from the village tap.');
}
// ------------------------------------------------------------------ K-2: making sauces (agungi, meju rack, jangdokdae)
const JANG = { jars: 3, rack: 4, dry: 2, ferment: 4, salt: 2, oijiDays: 3, cukes: 4, oiji: 4 };
const jarReady = x => x.start >= 0 && G.day - x.start >= (x.oiji ? JANG.oijiDays : JANG.ferment);
const jarBoil = () => Jg().jars.find(x => x.start >= 0 && x.oiji && !x.boiled && G.day > x.start && !jarReady(x));
const canOiji = () => Jg().jars.some(x => x.start < 0) && has('Cucumber', JANG.cukes) && has('Salt', JANG.salt);
function Jg() { if (!G.jang) G.jang = { hung: [], jars: [], lidsOpen: false, fireToday: false };
  while (G.jang.jars.length < JANG.jars) G.jang.jars.push({ start: -1, care: 0, rain: 0 }); return G.jang; }
const jarYield = (j, helper = 0) => { const b = (j.care >= 3) + (j.care >= 6) - (j.rain >= 2) + helper; return [Math.max(1, 2 + b), Math.max(1, 1 + b)]; };
const jarTaste = j => j.rain >= 2 ? "A little watery, but it's still yours." : j.care >= 6 ? 'Deep and rich. The sun is in it.' : j.care >= 3 ? 'A good, honest taste.' : "Mild. Next time I'll let it see more sun.";
function howTo(key, text) { if (unlock('howto_' + key)) showAnnounce(text, 8); }
function useAgungi() {
  const j = Jg();
  if (!j.fireToday) {
    if (!has('Wood')) { toast('You need a piece of firewood (Wood) to light the agungi.', 3); return; }
    remove('Wood', 1); j.fireToday = true; sfx('fire_whoosh', 0.45);
    toast('You light the agungi. The floor will be warm tonight. ([C] to cook here)', 4);
    howTo('agungi', '[#ffd84a]The agungi[/]\n\nThe kitchen fire also heats the floor of the room (ondol).\nLight it once a day with a piece of firewood, and you\'ll sleep warm.\n\nStanding here, press [#ffd84a][C][/] to cook without a campfire,\nand to boil soybeans into [#ffd84a]meju[/] (4 Soybeans + 1 Wood).');
    return;
  }
  panel = { kind: 'craft' };
}
function useMejuRack() {
  const j = Jg();
  const ready = j.hung.filter(d => G.day >= d).length; j.hung = j.hung.filter(d => G.day < d); if (ready) add('Dried Meju', ready);
  const have = G.inv['Fresh Meju'] || 0, hung = Math.min(have, JANG.rack - j.hung.length);
  for (let i = 0; i < hung; i++) j.hung.push(G.day + JANG.dry); if (hung) remove('Fresh Meju', hung);
  if (ready && hung) toast(`You took down ${ready} dried meju and hung ${hung} more.`, 3);
  else if (ready) toast(`You took down ${ready} dried meju. It smells nutty.`, 3);
  else if (hung) toast(`You hung ${hung} meju to dry. They'll be ready in ${JANG.dry} days.`, 3);
  else if (j.hung.length) toast(`The meju are still drying. (${j.hung.length} hanging)`, 2.5);
  else toast('A rack for drying meju. Boil soybeans into meju at the agungi first.', 3);
  if (hung) howTo('meju', '[#ffd84a]Drying meju[/]\n\nMeju dries slowly in the cold winter air.\nIn a few days, take the dried meju down and put it in a sauce jar\nat the jangdokdae with [#ffd84a]2 Salt[/].');
}
function useJangdok() {
  const j = Jg();
  const ready = j.jars.findIndex(jarReady);
  if (ready >= 0 && j.jars[ready].oiji) {   // F-2c
    const crisp = j.jars[ready].boiled, n = JANG.oiji + (crisp ? 1 : 0); j.jars[ready] = { start: -1, care: 0, rain: 0 }; add('Oiji', n); Su().oijiMade = (Su().oijiMade || 0) + n; sfx('harvest');
    changeHeart(2, crisp ? `You lift the stone: ${n} oiji. Crunch. You can hear it across the yard.` : `You lift the stone: ${n} oiji, wrinkled and salty. Just right.`); return;
  }
  if (ready >= 0) {
    const jar = j.jars[ready], [d, g] = jarYield(jar, unlocked('favor_jang') ? 1 : 0), taste = jarTaste(jar); j.jars[ready] = { start: -1, care: 0, rain: 0 };
    add('Doenjang', d); add('Ganjang', g); j.madeD = (j.madeD || 0) + d; j.madeG = (j.madeG || 0) + g; changeHeart(3, `You split your sauces: ${d} doenjang, ${g} ganjang. ${taste}`); return;
  }
  const empty = j.jars.findIndex(x => x.start < 0);
  if (empty >= 0 && has('Dried Meju') && has('Salt', JANG.salt)) {
    let filled = 0, e = empty;
    while (e >= 0 && has('Dried Meju') && has('Salt', JANG.salt)) { remove('Dried Meju', 1); remove('Salt', JANG.salt); j.jars[e] = { start: G.day, care: 0, rain: 0 }; filled++; e = j.jars.findIndex(x => x.start < 0); }
    toast(filled === 1 ? `You put the meju in a jar with salt water. In ${JANG.ferment} days it can be split into sauces.` : `You filled ${filled} jars with meju and salt water. In ${JANG.ferment} days they can be split into sauces.`, 4);
    howTo('jangdok', "[#ffd84a]Looking after the jars[/]\n\nOn sunny days, open the lids and let the sun in: the sauce gets deeper.\nWhen it rains or snows, close them, or rainwater gets in.\n(Press [#ffd84a][E][/] at the jangdokdae to open or close all the lids.)\nForgetting isn't a disaster. It just tastes a little milder.");
    return;
  }
  if (canOiji()) {   // F-2c
    remove('Cucumber', JANG.cukes); remove('Salt', JANG.salt); j.jars[empty] = { start: G.day, care: 0, rain: 0, oiji: true }; sfx('water');
    toast(`Cucumbers in, brine over, stone on top. Oiji in ${JANG.oijiDays} days.`, 4);
    howTo('oiji', "[#ffd84a]Making oiji[/]\n\nSummer cucumbers, salt water and a heavy stone.\nThe lids don't matter: rain can't get past the stone.\n\nFrom tomorrow, come back with [#ffd84a]1 Wood[/] and boil the brine once more\nto pour over them. They stay crunchier (and you get one more).\nIf you forget, it's still oiji.");
    return;
  }
  { const b = jarBoil(); if (b && has('Wood')) { remove('Wood', 1); b.boiled = true; sfx('fire_whoosh', 0.4); toast('You pour the brine off, boil it, let it cool, and pour it back. Under the stone again.', 3.5); return; } }
  j.lidsOpen = !j.lidsOpen; sfx('jar_lid');
  const n = j.jars.filter(x => x.start >= 0).length, st = n ? `  (${n} jar(s) fermenting)` : '';
  if (j.lidsOpen) toast((G.raining || G.snowing ? 'You opened the lids... in this weather? Rain will get in.' : 'You opened the jar lids to let the sun in.') + st, 3);
  else toast('You closed the jar lids.' + st, 2.5);
  if (!n) howTo('jang', '[#ffd84a]The jangdokdae[/]\n\nThis is where the sauces of the house are made.\n1. Boil [#ffd84a]4 Soybeans[/] into meju at the agungi\n2. Hang it on the meju rack to dry for a few days\n3. Put [#ffd84a]1 Dried Meju + 2 Salt[/] in an empty jar here\n4. After a while, split it into doenjang and ganjang.\nSoybeans and salt are sold at the market.');
}
// the agungi and the meju rack stand side by side: [E] goes to the nearest one only
function jangSpot() {
  const c = [['agungi', AGUNGI[0], AGUNGI[1] + 0.4, 1.5], ['rack', MEJURACK[0], MEJURACK[1] + 0.4, 1.1], ['jars', JANGDOK[0], JANGDOK[1] - 0.3, 1.5]]
    .map(([n, x, y, r]) => [n, Math.hypot(G.px - x, G.py - y), r]).filter(([, d, r]) => d <= r).sort((a, b) => a[1] - b[1]);
  return c.length ? c[0][0] : null;
}
function jangPrompt() {
  const j = Jg(), s = jangSpot();
  if (s === 'agungi') return j.fireToday ? '[E] Cook at the agungi' : has('Wood') ? '[E] Light the agungi (1 Wood)' : 'Agungi (needs 1 Wood to light)';
  if (s === 'rack') { const r = j.hung.filter(d => G.day >= d).length;
    return r ? `[E] Take down ${r} dried meju` : has('Fresh Meju') ? '[E] Hang meju to dry' : j.hung.length ? `Meju drying (${j.hung.length})` : 'Meju rack'; }
  if (s === 'jars') {
    { const rd = j.jars.find(jarReady); if (rd) return rd.oiji ? '[E] Take out the oiji' : '[E] Split the sauce'; }
    if (j.jars.some(x => x.start < 0) && has('Dried Meju') && has('Salt', JANG.salt)) return '[E] Put meju in the empty jars (1 Dried Meju + 2 Salt each)';
    if (canOiji()) return '[E] Make oiji (4 Cucumber + 2 Salt)';
    if (jarBoil() && has('Wood')) return '[E] Boil the brine again (1 Wood)';
    return j.lidsOpen ? '[E] Close the jar lids' : '[E] Open the jar lids';
  }
  return null;
}
function useHeap() {
  if (G.compostReady > 0) { const n = G.compostReady; G.compostReady = 0; add('Compost', n); toast(`You dig out ${n} bag(s) of dark, crumbly compost.`, 3); return; }
  const item = selectedItem();
  if (ORGANIC.has(item)) { const n = keys.ShiftLeft || keys.ShiftRight ? G.inv[item] : 1; remove(item, n); G.compostPoints += n; toast(`Into the heap: ${item} x${n}. Every two become a bag of compost by morning. (In the heap: ${G.compostPoints})`, 3.5); return; }
  toast(G.compostPoints ? `The heap is warm and quietly working. (${G.compostPoints} inside, ready by morning)` : 'A compost heap. Hold a crop, fruit, greens or food and press E to add it. (Shift+E: all of it)', 3.5);
}
function share() {
  const item = selectedItem(); const d = ITEMS[item];
  if (!d || !['Crop', 'Food', 'Fish'].includes(d.cat)) { toast('Hold crops, food or fish to share them with the village.'); return; }
  const room = 5 - (S().shareDay === G.day ? S().sharedToday : 0);
  if (room <= 0) { toast('The sharing box is full for today. Come back tomorrow!'); return; }
  const per = Math.max(1, Math.floor(d.sell / 10)); const count = Math.min(G.inv[item], keys.ShiftLeft || keys.ShiftRight ? Math.ceil(room / per) : 1);
  remove(item, count); if (S().shareDay !== G.day) { S().shareDay = G.day; S().sharedToday = 0; }
  const got = Math.min(per * count, room); S().sharedToday += got; S().kindness += got;
  toast(`You shared ${item} x${count}.  [#ff9fc4]Kindness +${got}[/]  (${S().kindness}/60)`);
  addKindness(got, true); report('share');
}
function fish(at = POND, lake = false) {
  if (!fishing) {
    if (!has('Fishing Rod')) { toast('You need a fishing rod. Maybe someone nearby has an old one?'); return; }
    if (!useEnergy(3)) return; fishing = { state: 'wait', t: 1.5 + Math.random() * 3, at, lake }; toast('You cast your line... wait for it.', 2); return;
  }
  if (fishing.state === 'wait') { fishing = null; toast('Too early! The fish swam away.'); return; }
  const onLake = fishing.lake; fishing = null;
  const koi = 0.03 + 0.07 * G.heart / 100 + 0.02 * perk('water'); const r = Math.random();
  const f = onLake ? lakeCatch(r) : r < koi ? 'Golden Koi' : r < koi + 0.07 ? 'Old Boot' : r < koi + 0.42 ? 'Carp' : 'Minnow';
  const first = !S().fish[f]; add(f); onFishCaught();
  if (f !== 'Old Boot') { S().fish[f] = (S().fish[f] || 0) + 1; report('fish', f); }
  if (f === 'Golden Koi') { showAnnounce('[#ffd84a]Golden Koi![/]\n\nIt shimmers like sunlight on water.', 4); if (first) changeHeart(5, 'A once-in-a-lifetime catch!'); }
  else toast(f === 'Old Boot' ? "You caught... an Old Boot. Well, it's something." : `You caught a ${f}!` + (first ? '  [#9dff9d](new!)[/]' : ''));
}
const starVineOpen = () => unlocked('starhill') && G.hour >= 20 && !G.raining && !G.snowing;

// ------------------------------------------------------------------ panels (shop / craft / journal / album)
let hits = [];  // clickable regions for the current frame
function hit(x, y, w, h, fn) { hits.push({ x, y, w, h, fn }); }
function shopStock() {
  const list = SHOP.slice();
  if (unlocked('shop_sunflower')) list.push(['Sunflower Seed', 60]);
  if (S().season >= 1) list.push(['Rice Flour', 15]); if (S().season === 1) list.push(['Pepper Seedling', 25]);   // F-1
  if (S().season === 2) list.push(['Cucumber Seedling', 20]);   // F-2c
  if (S().season === 3) list.push(['Cabbage Seedling', 20]);   // F-3c
  if (S().season >= 3) list.push(['Pumpkin Seed', 70]);
  if (isMarketDay(G.day)) list.push(...FAIR_STOCK);
  if (!has('Mattock')) list.push(['Mattock', 150]);
  return list.filter(([n]) => { const d = ITEMS[n]; return !(d.cat === 'Seed' && d.crop && CROPS[d.crop].season > S().season); });
}
function canCraft(r) {
  const atAgungi = G.scene === 'farm' && near(AGUNGI[0], AGUNGI[1] + 0.4, 2.0);
  if (r.station && !has(r.station) && !(atAgungi && (r.station === 'Campfire' || r.station === 'Agungi'))) return r.station === 'Agungi' ? 'Stand at the agungi to make this.' : `Needs a ${r.station}.`;
  for (const [n, c] of r.req) if (!has(n, c)) return `Not enough ${n}.`;
  return null;
}
function drawPanel() {
  if (!panel) return;
  hit(0, 0, CW, CH, () => {}); // block clicks to the world while a panel is open (checked last)
  const x = 124, y = 70, w = 900, h = 500; box(x, y, w, h);
  ctx.textBaseline = 'top';
  const close = () => { panel = null; };
  if (panel.kind === 'shop') {
    drawRich(`[#ffd84a]Market[/]   Gold ${G.gold}G   Today's demand: ${G.market.demand} (+50%)`, x + 24, y + 20, 24, 820);
    ['buy', 'sell'].forEach((t, i) => {
      const bx = x + 24 + i * 120, by = y + 60; box(bx, by, 110, 40, panel.tab === t ? '#5a3f2a' : '#2a201a', panel.tab === t ? '#ffd84a' : '#8a6a4a');
      drawRich(t === 'buy' ? 'Buy' : 'Sell', bx + 55, by + 10, 22, 100, 'center'); hit(bx, by, 110, 40, () => { panel.tab = t; });
    });
    const rows = panel.tab === 'buy' ? shopStock().map(([n, p]) => ({ n, label: `${p}G`, fn: () => { if (G.gold >= p) { G.gold -= p; add(n); toast(`Bought ${n}.`, 1.6); } else toast('Not enough gold!'); } }))
      : Object.keys(G.inv).filter(canSell).sort((a, b) => sortKey(a) - sortKey(b)).map(n => ({ n, label: `x${G.inv[n]}  ${sellPrice(n)}G${n === G.market.demand ? ' *' : ''}`, fn: () => { const p = sellPrice(n); remove(n); G.market.sold[n] = (G.market.sold[n] || 0) + 1; addGold(p); toast(`Sold ${n} for ${p}G.`, 1.6); } }));
    rows.slice(0, 18).forEach((r, i) => {   // six rows of three (W-1: more to buy)
      const cx = x + 24 + (i % 3) * 290, cy = y + 114 + Math.floor(i / 3) * 62;
      box(cx, cy, 276, 56, '#2a201a', '#8a6a4a');
      const im = IMG[iconKey(r.n)]; if (im) ctx.drawImage(im, cx + 8, cy + 6, 44, 44);
      drawRich(r.n, cx + 60, cy + 7, 18, 210); drawRich(`[#ffd84a]${r.label}[/]`, cx + 60, cy + 30, 18, 210);
      hit(cx, cy, 276, 56, r.fn);
    });
    if (!rows.length) drawRich('Nothing to sell yet. Tools cannot be sold.', x + 24, y + 130, 20, 800, 'left', '#c8c0b0');
    drawRich('Click to buy / sell one.   [E] or [Esc] Close', x + w - 24, y + h - 40, 18, 700, 'right', '#c8c0b0');
  } else if (panel.kind === 'craft') {
    drawRich('[#ffd84a]Crafting[/]   Cooking needs a Campfire in your bag.', x + 24, y + 20, 24, 840);
    const list = RECIPES.filter(r => !r.lock || unlocked(r.lock));
    list.forEach((r, i) => {
      const cx = x + 24 + (i % 2) * 432, cy = y + 66 + Math.floor(i / 2) * 76; const why = canCraft(r);
      box(cx, cy, 420, 68, why ? '#241b16' : '#2f3a22', why ? '#6a5a4a' : '#9dff9d');
      const im = IMG[iconKey(r.out)]; if (im) ctx.drawImage(im, cx + 8, cy + 8, 52, 52);
      drawRich(`${r.out}${r.n > 1 ? ' x' + r.n : ''}`, cx + 70, cy + 8, 19, 340, 'left', why ? '#b8ab98' : '#f6efe2');
      drawRich(r.req.map(([n, c]) => `${n} x${c}`).join(', ') + (r.station ? `  [${r.station}]` : ''), cx + 70, cy + 34, 15, 340, 'left', '#c8c0b0');
      hit(cx, cy, 420, 68, () => {
        const why2 = canCraft(r); if (why2) { toast(why2); return; }
        r.req.forEach(([n, c]) => remove(n, c)); add(r.out, r.n);
        if (ITEMS[r.out].tool === 'can') G.water = waterCap();
        toast(`Crafted ${r.out}!`); report('craft', r.out);
      });
    });
    drawRich('[C] or [Esc] Close', x + w - 24, y + h - 40, 18, 400, 'right', '#c8c0b0');
  } else if (panel.kind === 'journal') {
    const s = S(); const sp = s.spirit; const L = [];
    L.push(`[#ffd84a]Journal[/]   Day ${G.day}   [${SEASON_COLOR[s.season]}]${SEASONS[s.season]}[/]` + (w2Next() ? `  (${w2Next()})` : s.season === 0 ? `  (spring comes after Jeongwol Daeboreum${Rt().boreumDay > 0 ? ' (day ' + Rt().boreumDay + ')' : ''})` : s.season === 2 ? `  (autumn comes after Boknal (day ${(G.story.seasonStart || 1) + 17}))` : s.season < 3 ? `  (${SEASONS[s.season + 1]} in about ${Math.max(0, PACE.days[s.season] - seasonDays())} day(s))` : Au().gimjangDone ? "  (the year's work is done)" : `  (the year closes with kimjang (day ${(G.story.seasonStart || 1) + 19}))`));
    L.push(`[#ff8fb1]Heart[/] ${Math.round(G.heart)}/100   Gold ${G.gold}   Album ${photoTotal()}/24`);
    L.push(''); L.push('[#ffd84a]Villagers[/]');
    VILLAGERS.filter(vHere).forEach(v => { const p = villagerProgress(v.id), n = v.chapters.length, d = Math.min(p.wish, n); L.push(`${v.name}  [${'#'.repeat(d)}${'-'.repeat(n - d)}]  ` + (!p.met ? '[#a0a0a0]not met yet[/]' : vRestored(v) ? '[#9dff9d]colors restored[/]' : ((vNext(v).sn || 0) > S().season ? `more in ${SEASONS[vNext(v).sn]}` : vNotYet(vNext(v)) ? (vNext(v).from > 12 ? 'more after the rice harvest' : 'more after Chuseok') : 'Next: ' + vNext(v).hint + (vReady(v) ? '' : ' (give it a day or two)')))); });
    { const nt = w2On() && W2().snowDone ? null : nailText(); if (nt) L.push(`\n[#f06a80]Fingernails[/]  ${nt}`); }   // F-2c
    if (sp.found) L.push(`\n[#ff9fc4]Spirit[/]  ${FORM_NAMES[spiritForm(sp)]}   [#ffd84a]Sun ${sp.pts[0]}[/]  [#9dff9d]Earth ${sp.pts[1]}[/]  [#8fd0ff]Water ${sp.pts[2]}[/]  [#ff9fc4]Bloom ${sp.pts[3]}[/]   forms ${sp.forms.length}/10`);
    L.push(`\n[#ffb6d0]Kindness[/] ${s.kindness}/60  ` + (unlocked('starhill') ? `Star Hill open on clear nights. Stars caught: ${s.starsTotal}` : `(sharing box today ${S().shareDay === G.day ? S().sharedToday : 0}/5)`));
    if (s.forest.open) L.push(`[#9dff9d]Forest[/]  clearings restored ${forestRestored()}/3   ${s.forest.treeAwake ? 'The old zelkova is awake.' : 'The old zelkova is asleep.'}`);
    if (s.hill.open) L.push(`[#ffb070]Sunset Hill[/]  orchard trees revived ${hillRevived()}/6   on the drying rack: ${s.hill.drying.length}`);
    if (s.lake.open) L.push(`[#8fd0ff]Lake[/]  clear parts ${lakeZones()}/3   fish released ${s.lake.released}` + (lakeClear() ? '   Fireflies come out at night.' : `   ${LAKE_THRESH.find(t => s.lake.clarity < t) - s.lake.clarity} more to clear the next part`));
    L.push(`\n[#8fb8ff]Fish caught[/]  ` + ['Minnow', 'Carp', 'Golden Koi', 'Bluegill', 'Moonfin', 'Glassfish'].map(f => s.fish[f] ? `${f} x${s.fish[f]}` : '???').join('   '));
    { let size = 20; while (size > 14 && richLines(L.join('\n'), size, 840, '#f6efe2').length * size * 1.3 > h - 64) size--; drawRich(L.join('\n'), x + 30, y + 24, size, 840); }   // F-2c: shrinks to fit once the village is full
    drawRich('[J] or [Esc] Close', x + w - 24, y + h - 40, 18, 400, 'right', '#c8c0b0');
  } else if (panel.kind === 'demoEnd') { drawDemoEnd();
  } else if (panel.kind === 'credits') { drawCredits();
  } else if (panel.kind === 'choice') {
    ctx.fillStyle = 'rgba(0,0,0,0.45)'; ctx.fillRect(0, 0, CW, CH);
    const bw = 760, bh = 420, bx = (CW - bw) / 2, by = (CH - bh) / 2; box(bx, by, bw, bh);
    drawRich(`[#ffd84a]${panel.title}[/]`, CW / 2, by + 28, 22, 700, 'center');
    panel.options.forEach((o, i) => { const oy = by + 100 + i * 68; box(bx + 50, oy, bw - 100, 56, 'rgba(32,24,18,0.95)', '#735638');
      drawRich(`[#ffd84a][${i + 1}][/]  ${o}`, bx + 72, oy + 16, 20, bw - 140); hit(bx + 50, oy, bw - 100, 56, () => { const pk = panel.pick; panel = null; pk(i); }); });
  } else if (panel.kind === 'view') {
    ctx.fillStyle = 'rgba(10,8,12,0.94)'; ctx.fillRect(0, 0, CW, CH);
    const vw = 1024, vh = 576, vx = (CW - vw) / 2, vy = 14;
    ctx.fillStyle = '#c89552'; ctx.fillRect(vx - 4, vy - 4, vw + 8, vh + 8);
    ctx.imageSmoothingEnabled = false;
    for (const key of panel.layers) { const im = IMG['World/' + key]; if (im) ctx.drawImage(im, vx, vy, vw, vh); }
    drawRich(panel.caption, CW / 2, vy + vh + 18, 18, 1100, 'center');
    drawRich('[E] or [Esc] Close', CW / 2, vy + vh + 44, 15, 600, 'center', '#c8c0b0');
  } else if (panel.kind === 'map') {
    ctx.fillStyle = 'rgba(10,8,12,0.94)'; ctx.fillRect(0, 0, CW, CH);
    const vw = 1024, vh = 576, vx = (CW - vw) / 2, vy = 14, k = vw / VMAP.width;
    ctx.fillStyle = '#c89552'; ctx.fillRect(vx - 4, vy - 4, vw + 8, vh + 8);
    ctx.imageSmoothingEnabled = false;
    const fogged = VMAP_IDS.filter(id => !vmapOpen(id));
    for (const key of ['vmap', ...fogged.map(id => 'vmap_fog_' + id)]) { const im = IMG['World/' + key]; if (im) ctx.drawImage(im, vx, vy, vw, vh); }
    for (const r of VMAP.regions) {
      const open = vmapOpen(r.id), who = open ? vmapWho(r.id) : '';
      const col = open ? '#3d291a' : '#605c62';
      ctx.font = '17px ' + FONT; const tw = Math.max(ctx.measureText(VMAP_NAME[r.id]).width, (ctx.font = '13px ' + FONT, ctx.measureText(vmapStatus(r.id)).width), who ? (ctx.font = '12px ' + FONT, ctx.measureText(who).width) : 0);
      ctx.fillStyle = 'rgba(242,232,204,0.82)'; ctx.fillRect(vx + r.labelX * k - tw / 2 - 8, vy + r.labelY * k - 3, tw + 16, who ? 54 : 40);
      drawRich(VMAP_NAME[r.id], vx + r.labelX * k, vy + r.labelY * k, 17, 260, 'center', col);
      drawRich(vmapStatus(r.id), vx + r.labelX * k, vy + r.labelY * k + 20, 13, 260, 'center', col);
      if (who) drawRich(who, vx + r.labelX * k, vy + r.labelY * k + 37, 12, 260, 'center', col);
    }
    const here = VMAP.regions.find(r => r.id === vmapHere()), pin = IMG['World/vmap_pin'];
    if (here && pin) { const bob = Math.round(Math.abs(Math.sin(performance.now() / 333)) * 3) * 2; ctx.drawImage(pin, vx + here.pinX * k - pin.width, vy + here.pinY * k - pin.height * 2 - bob, pin.width * 2, pin.height * 2); }
    const fogText = fogged.length ? `Fog still hangs over ${fogged.length} place(s). Take care of yourself and it will lift.` : 'The fog is gone. The whole valley is yours to walk.';
    drawRich(`[#ffd84a]Village Map[/]   ${fogText}`, CW / 2, vy + vh + 18, 18, 1100, 'center');
    drawRich('[M] or [Esc] Close', CW / 2, vy + vh + 44, 15, 600, 'center', '#c8c0b0');
  } else if (panel.kind === 'album') {
    const page = panel.page; const reached = page === 4 || page <= S().highest;
    const count = PHOTOS.filter(p => p.season === page && S().photos.includes(p.id)).length;
    drawRich(page === 4 ? `[#ffd84a]${WT.a_page}[/]   ${count}/3` : `[${SEASON_COLOR[page]}]${SEASONS[page]}[/]   ${count}/6`, x + w / 2, y + 18, 30, 800, 'center');
    PHOTOS.filter(p => p.season === page).forEach((p, i) => {
      const cx = x + 40 + (i % 3) * 280, cy = y + 74 + Math.floor(i / 3) * 200; const taken = S().photos.includes(p.id);
      ctx.fillStyle = taken ? '#f6efe2' : '#7a7068'; ctx.fillRect(cx, cy, 250, 140);
      const im = IMG[p.sprite];
      if (im) { const k = p.sprite.startsWith('Photos/') ? 1.5 : Math.min(110 / im.height, 210 / im.width); const iw = im.width * k, ih = im.height * k;
        ctx.save(); if (!taken) ctx.filter = 'brightness(0.12) saturate(0)'; ctx.drawImage(im, cx + 125 - iw / 2, cy + 70 - ih / 2, iw, ih); ctx.restore(); }
      drawRich(taken ? p.title : '???', cx + 125, cy + 148, 18, 250, 'center', taken ? '#ffd84a' : '#d8ccbc');
      if (!taken && reached) drawRich(p.hint, cx + 125, cy + 170, 14, 250, 'center', '#a89888');
    });
    drawRich(reached ? `[<-] [->] Season    [P] Close    Total ${photoTotal()}/24` : "This season hasn't come yet. Keep living well.", x + w / 2, y + h - 40, 18, 800, 'center', '#c8c0b0');
  }
  void close;
}

// ------------------------------------------------------------------ update
let frame = 0, speed = 1, last = 0;
function update(dt) {
  if (jwibul) { jwibul.t += dt; if (jwibul.t >= 2.6) { const d = jwibul.done; jwibul = null; d(); } }   // K-4: jwibul ring
  frame++;
  if (screen) { updateScreen(dt); clearPressed(); return; }
  updateBroadcast(dt, pressed.Space || pressed.Enter);
  { const st = guideStep(); if (st === 3) { unlock('guide_done'); toast('Your first day went well. From here, live as you like.  [M] map  [J] journal', 7); } }
  for (const t of toasts) t.t -= dt; toasts = toasts.filter(t => t.t > 0);
  if (announce) { announce.t -= dt; if (announce.t <= 0) announce = null; }

  // dialogue input
  if (dialogue && dialogue.born !== frame) {
    if (dialogue.choice) {
      if (pressed.KeyY) { const c = dialogue.choice; dialogue = null; c.yes && c.yes(); }
      else if (pressed.KeyN || pressed.Escape) { const c = dialogue.choice; dialogue = null; c.no && c.no(); }
    } else if (pressed.KeyE || pressed.Space || pressed.Enter) {
      dialogue.i++; if (dialogue.i >= dialogue.lines.length) { const d = dialogue.done; dialogue = null; d && d(); }
    }
    clearPressed(); return;
  }
  if (panel && panel.kind === 'credits') {
    panel.left -= dt; if (pressed.KeyE || pressed.Space || pressed.Enter || (panel.left <= 0 && panel.page < panel.pages.length - 1)) creditsNext();
    clearPressed(); return;
  }
  if (panel && panel.kind === 'demoEnd') {
    if (panel.page < 3 && (pressed.KeyE || pressed.Space || pressed.Enter)) panel.page++;
    else if (panel.page >= 3 && pressed.Digit1) window.open(STORE.url, '_blank');
    else if (panel.page >= 3 && pressed.Digit2) { panel = null; screen = { kind: 'title', sel: 0, confirm: false }; }
    clearPressed(); return;
  }
  if (!panel && demoEndPending && !announce && !dialogue) { demoEndPending = false; panel = { kind: 'demoEnd', page: 0 }; }
  if (panel && panel.kind === 'choice') {
    for (let i = 0; i < panel.options.length; i++) if (pressed['Digit' + (i + 1)]) { const pk = panel.pick; panel = null; pk(i); break; }
    clearPressed(); return;
  }
  if (panel && panel.kind === 'view' && panel.onClose && (pressed.Escape || pressed.KeyE || pressed.Space)) { const cb = panel.onClose; panel = null; clearPressed(); cb(); return; }
  if (panel) {
    if (pressed.Escape || (panel.kind === 'view' && (pressed.KeyE || pressed.Space)) || (panel.kind === 'shop' && pressed.KeyE) || (panel.kind === 'craft' && pressed.KeyC) || (panel.kind === 'journal' && pressed.KeyJ) || (panel.kind === 'album' && pressed.KeyP) || (panel.kind === 'map' && pressed.KeyM)) panel = null;
    else if (panel.kind === 'album') { if (pressed.ArrowLeft) panel.page = (panel.page + (w2On() ? 4 : 3)) % (w2On() ? 5 : 4); if (pressed.ArrowRight) panel.page = (panel.page + 1) % (w2On() ? 5 : 4); }
    clearPressed(); return;
  }
  if (announce && (pressed.Space || pressed.Enter) && performance.now() - announce.born > 500) announce = null;
  if (G.dead) { clearPressed(); return; }

  // haggle minigame
  if (G.scene === 'haggle') {
    if (!haggle.done) {
      haggle.v += haggle.dir * 2 * dt; if (haggle.v >= 1) { haggle.v = 1; haggle.dir = -1; } if (haggle.v <= 0) { haggle.v = 0; haggle.dir = 1; }
      if (pressed.Space) {
        const d = Math.abs(haggle.v - 0.5); let bonus = 0, text;
        if (d <= 0.1 * 0.35) { bonus = 0.5; text = 'PERFECT! Today\'s sell prices +50%'; } else if (d <= 0.1) { bonus = 0.25; text = 'Deal! Today\'s sell prices +25%'; } else text = 'Haggle failed... Try again next market day.';
        G.market.haggled = true; G.market.haggle = Math.max(G.market.haggle, bonus); if (bonus) { changeHeart(1, 'A friendly haggle with the old farmer.'); report('haggle'); }
        haggle = { done: true, text, t: 2.2 };
      }
    } else { haggle.t -= dt; if (haggle.t <= 0) go('market', HAGGLER[0], HAGGLER[1] - 1.1); }
    clearPressed(); return;
  }

  // time + needs
  const hours = dt * 3 * speed / 60;   // K-5: 3 game minutes per second (a day ~6 min)
  updateShower(); G.minute += dt * 3 * speed; while (G.minute >= 60) { G.minute -= 60; G.hour++; if (G.hour === 17 && G.scene === 'market' && unlocked('bell_up')) { sfx('school_bell', 0.5); toast("(The bell. Five o'clock. Straighten your back.)", 2.5); } }
  if (G.hour >= 24 && !G.warnedMid) { G.warnedMid = true; toast("It's midnight. You should go to bed soon."); }
  if (G.hour >= 26) { endDay(true); go('home', -2.9, 0); clearPressed(); return; }   // H-1: wake beside the bedding
  G.hunger = Math.max(0, G.hunger - 5 * hours); G.thirst = Math.max(0, G.thirst - 5 * hours);   // W-1: 7 → 5
  if (G.hunger <= 0 || G.thirst <= 0) { G.log.starved = true; G.health -= 15 * hours; if (G.health <= 0) { G.health = 0; G.dead = true; showAnnounce('[#ff8080]You collapsed...[/]\n\nTake better care of yourself.\n\nPress "새로 시작" below to try again.', 9999); } }
  else if (G.hunger > 50 && G.thirst > 50) G.health = Math.min(100, G.health + 2 * hours);
  if (G.hunger < 20 && !G.warnedH) { G.warnedH = true; toast("You're getting hungry. (Right-click / F to eat)"); } if (G.hunger > 30) G.warnedH = false;
  if (G.thirst < 20 && !G.warnedT) { G.warnedT = true; toast(has('Homemade Barley Tea') || has('Barley Tea') ? "You're thirsty. Drink your barley tea. (Right-click / F)" : G.scene === 'market' ? "You're thirsty. Drink at the tap beside the village hall (E)." : "You're thirsty. Drink at the well (E)."); } if (G.thirst > 30) G.warnedT = false;

  // movement
  let mx = (keys.KeyD || keys.ArrowRight ? 1 : 0) - (keys.KeyA || keys.ArrowLeft ? 1 : 0);
  let my = (keys.KeyW || keys.ArrowUp ? 1 : 0) - (keys.KeyS || keys.ArrowDown ? 1 : 0);
  if (act) { act.t -= dt; if (act.t <= 0) act = null; }
  for (const f of fx) { f.t += dt; if (!f.pop) { f.vy -= f.g * dt; f.x += f.vx * dt; f.y += f.vy * dt; } } fx = fx.filter(f => f.t < f.life);
  if (wavePending && !announce && !dialogue && !panel && !screen) {
    const big = wavePending === 'big'; wavePending = null;
    const grow = big ? 2.0 : 1.3, hold = big ? 0.6 : 0.3, fade = big ? 1.0 : 0.7;
    const s = S().season, cols = s === 2 ? ['#5aa648', '#93d66a'] : s === 3 ? ['#ec8a2c', '#dc3a3e', '#f0cf48'] : ['#ffb6d0', '#ffe0ea'];
    wave = { t: 0, big, grow, hold, fade, dur: grow + hold + fade, sparks: Array.from({ length: big ? 14 : 9 }, (_, i) => [i / (big ? 14 : 9) * Math.PI * 2, Math.random() * 6]),
             leaves: big ? Array.from({ length: 16 }, (_, i) => { const a = Math.random() * Math.PI * 2, sp = 70 + Math.random() * 100; return { a, d: 25 + Math.random() * 40, vx: Math.cos(a) * sp, vy: (-Math.sin(a) + 0.3) * sp, col: cols[i % cols.length] }; }) : [] };
  }
  if (wave) { wave.t += dt; if (wave.t >= wave.dur) wave = null; }
  const moving = (mx || my) && !act;
  if (moving) {
    const l = Math.hypot(mx, my); let sp = 5 * (G.hunger <= 0 || G.thirst <= 0 ? 0.6 : 1);
    const ox = G.px, oy = G.py;
    const tiles = G.scene === 'forest' || G.scene === 'lake' || G.scene === 'sunset' || G.scene === 'farm' || (G.scene === 'market' && !roomAt(G.px, G.py));
    G.px += mx / l * sp * dt; if (tiles && feetBlocked()) G.px = ox;   // trees, water, the old tree, logs, reeds
    G.py += my / l * sp * dt; if (tiles && feetBlocked()) G.py = oy;
    if (Math.abs(mx) > Math.abs(my)) { G.dir = 'side'; G.facingLeft = mx < 0; } else G.dir = my > 0 ? 'up' : 'down';
    G.stepT += dt; if (G.stepT > 0.125) { G.stepT = 0; G.step = (G.step + 1) % 4; if (G.step % 2 === 0) sfx(G.scene === 'home' || roomAt(G.px, G.py) ? 'step_floor' : S().season === 0 ? 'step_snow' : 'step_dirt', 0.5, 0.15); }
  } else G.step = 0;
  clampPlayer();

  // portals
  if (G.scene === 'farm') {
    const open = MAP.exits.find(e => !e.locked && inRect(exitRect(e), G.px, G.py));
    if (near(DOOR[0], DOOR[1], 0.7)) go('home', 2.77, -1.4);
    else if (open) go(open.to.toLowerCase(), open.spawnX, open.spawnY);          // the end of the road is the way to the market
    const gate = MAP.exits.find(e => areaOpen(e.to) && inRect(exitRect(e), G.px, G.py));
    if (gate && G.scene === 'farm') {
      const R = REGIONS[gate.to], a = R.map.arrivals.find(a => a.from === 'Farm'); go(R.scene, a.x, a.y); toast(R.line);
    }
    const thorn = MAP.exits.find(e => e.locked && !areaOpen(e.to) && inRect(exitRect(e), G.px, G.py - 0.4, 0.5));
    if (thorn && performance.now() > (G.signT || 0)) {
      G.signT = performance.now() + 4000;
      toast(S().season >= SEASONS.indexOf(thorn.locked) ? 'The gray thorns have started to loosen... Not yet, but soon.' : thorn.sign, 3.5);
    }
  }
  if (G.scene === 'sunset') { const back = HILL.exits.find(e => inRect(exitRect(e), G.px, G.py)); if (back) go('farm', back.spawnX, back.spawnY); }
  if (G.scene === 'home' && endingReady() && !announce && !dialogue && !panel) startHomeEnding();
  if (G.scene === 'lake') {
    const back = LAKE.exits.find(e => inRect(exitRect(e), G.px, G.py)); if (back) go('farm', back.spawnX, back.spawnY);
    const l = Lk(); const i = l.forage.findIndex(([x, y]) => near(x + 0.5, y + 0.4, 0.45));
    if (i >= 0) { const [, , item] = l.forage.splice(i, 1)[0]; add(item); toast(`You found ${item}.`, 2.5); }
    if (fishing) {
      fishing.t -= dt;
      if (fishing.state === 'wait' && fishing.t <= 0) { fishing.state = 'bite'; fishing.t = 0.9 + 0.2 * perk('water'); toast('[#ffd84a]!![/]  Something\'s biting! Press E!', 1); }
      else if (fishing.state === 'bite' && fishing.t <= 0) { fishing = null; toast('It got away...'); }
      if (fishing && !near(fishing.at[0], fishing.at[1], 2.2)) { fishing = null; toast('You reeled in your line.'); }
    }
  }
  if (G.scene === 'forest') {
    const back = FOREST.exits.find(e => inRect(exitRect(e), G.px, G.py)); if (back) go('farm', back.spawnX, back.spawnY);
    const f = F(); const i = f.forage.findIndex(([x, y]) => near(x + 0.5, y + 0.4, 0.45));
    if (i >= 0) { const [, , item] = f.forage.splice(i, 1)[0]; add(item); toast(item === 'Acorn' ? 'You found an Acorn! Plant it in a clearing.' : `You found ${item}.`, 2.5); }
  }
  if (G.scene === 'farm') {
    for (const ob of objectsFor('farm')) if (near(ob.x, ob.y, ob.kind === 'apple' ? 0.45 : 0.55)) gather(ob);
    if (fishing) {
      fishing.t -= dt;
      if (fishing.state === 'wait' && fishing.t <= 0) { fishing.state = 'bite'; fishing.t = 0.9 + 0.2 * perk('water'); toast('[#ffd84a]!![/]  Something\'s biting! Press E!', 1); }
      else if (fishing.state === 'bite' && fishing.t <= 0) { fishing = null; toast('It got away...'); }
      if (fishing && !near(fishing.at[0], fishing.at[1], 2.2)) { fishing = null; toast('You reeled in your line.'); }
    }
  } else if (G.scene === 'home') { if (G.py < -1.95 && G.px > 2.4 && G.px < 3.15) go('farm', ...arrival('Home')); }   // H-1: out the sliding door
  else if (G.scene === 'market') { if (G.px < -8.5 && Math.abs(G.py) < 1.3) go('farm', ...arrival('Market')); }
  else if (G.scene === 'hill') updateStars(dt);

  // spirit follows
  if (G.spirit) {
    const tx = G.px - 0.46, ty = G.py + 0.41 + Math.sin(performance.now() / 400) * 0.06;
    G.spirit.vx = (tx - G.spirit.x); G.spirit.x += (tx - G.spirit.x) * Math.min(1, dt * 5); G.spirit.y += (ty - G.spirit.y) * Math.min(1, dt * 5);
    G.spirit.pulse = Math.max(0, G.spirit.pulse - dt * 2.5);
  }
  updateWaiting();
  VILLAGERS.forEach(v => v.pulse = Math.max(0, (v.pulse || 0) - dt * 2));
  for (const k in debrisPunch) { debrisPunch[k] -= dt * 6; if (debrisPunch[k] <= 0) delete debrisPunch[k]; }

  // keys
  if (pressed.KeyE) interact();
  if (pressed.KeyF) eat(selectedItem());
  if (pressed.KeyG) feedSpirit();
  if (pressed.KeyC) panel = { kind: 'craft' };
  if (pressed.KeyJ) panel = { kind: 'journal' };
  if (pressed.KeyP) panel = { kind: 'album', page: w2On() ? 4 : S().season };
  if (pressed.KeyM) panel = { kind: 'map' };
  for (let i = 1; i <= 8; i++) if (pressed['Digit' + i]) { const it = hotbarItems(); if (hotOffset + i - 1 < it.length) selectIndex(hotOffset + i - 1); }
  clearPressed();
}
function feetBlocked() {
  if (G.scene === 'market') { for (const [dx, dy] of [[-0.2, -0.5], [0.2, -0.5], [-0.2, -0.28], [0.2, -0.28]]) if (!villageWalk(G.px + dx, G.py + dy)) return true; return false; }
  const blocked = G.scene === 'lake' ? lakeBlocked : G.scene === 'sunset' ? hillBlocked : G.scene === 'farm' ? farmBlocked : forestBlocked;
  for (const [dx, dy] of [[-0.2, -0.5], [0.2, -0.5], [-0.2, -0.28], [0.2, -0.28]]) if (blocked(Math.floor(G.px + dx), Math.floor(G.py + dy))) return true;
  return false;
}
function clampPlayer() {
  const s = sc(); let minX = s.cx - s.ww / 2 + 0.4, maxX = s.cx + s.ww / 2 - 0.4, minY = s.cy - s.wh / 2 + 0.6, maxY = s.cy + s.wh / 2 - 0.9;
  if (G.scene === 'farm') { minX = MAPB.x0 + 0.3; maxX = MAPB.x1 - 0.3; minY = MAPB.y0 + 0.5; maxY = Math.abs(G.px + 0.5) > 1.2 ? MAPB.y1 - 0.8 : MAPB.y1 - 0.35; }
  if (G.scene === 'forest') { minX = FORB.x0 + 0.3; maxX = FORB.x1 - 0.3; minY = FORB.y0 + 0.5; maxY = FORB.y1 - 0.8; }
  if (G.scene === 'lake') { minX = LAKB.x0 + 0.3; maxX = LAKB.x1 - 0.3; minY = LAKB.y0 + 0.5; maxY = LAKB.y1 - 0.8; }
  if (G.scene === 'sunset') { minX = HILB.x0 + 0.3; maxX = HILB.x1 - 0.3; minY = HILB.y0 + 0.5; maxY = HILB.y1 - 0.8; }
  if (G.scene === 'market') { minX = VILB.x0 + 0.3; maxX = VILB.x1 - 0.3; minY = VILB.y0 + 0.5; maxY = 2.4; }   // V-1
  if (G.scene === 'home') { minX = -4.1; maxX = 4.1; maxY = 1.7; minY = G.px > 2.45 && G.px < 3.1 ? -2.1 : -1.55; }   // H-1: the ondol room, the door in the front wall
  if (G.scene === 'hill') { minX = -8.4; maxX = 8.4; minY = -4.6; maxY = -1.2; }
  const room = roomAt(G.px, G.py);
  if (room) {   // H-2: inside: the room's walls, the door in the front wall
    const [lx, back] = roomW(room, 6, room.wallH), [rx, front] = roomW(room, room.w - 6, room.h - room.frontH);
    const d0 = roomW(room, room.doorX0, 0)[0], d1 = roomW(room, room.doorX1 + 1, 0)[0], inDoor = G.px > d0 + 0.15 && G.px < d1 - 0.15;
    minX = lx + 0.3; maxX = rx - 0.3; maxY = back + 0.4; minY = inDoor ? front - 0.1 : front + 0.45;
    if (inDoor && G.py - 0.4 < front - 0.3) { G.px = room.exitX; G.py = room.exitY; return; }   // out the door, back to the lane
  }
  G.px = Math.max(minX, Math.min(maxX, G.px)); G.py = Math.max(minY, Math.min(maxY, G.py));
  if (room) for (const f of room.furniture) {   // furniture: push the feet out of each rect
    const [x0, y1] = roomW(room, f.x0, f.y0), [x1, y0] = roomW(room, f.x1, f.y1), fy = G.py - 0.4;
    if (G.px > x0 - 0.15 && G.px < x1 + 0.15 && fy > y0 - 0.1 && fy < y1 + 0.1) {
      const d = [[G.px - (x0 - 0.15), 'l'], [(x1 + 0.15) - G.px, 'r'], [fy - (y0 - 0.1), 'd'], [(y1 + 0.1) - fy, 'u']].sort((a, b) => a[0] - b[0])[0];
      if (d[1] === 'l') G.px = x0 - 0.15; else if (d[1] === 'r') G.px = x1 + 0.15; else if (d[1] === 'd') G.py = y0 - 0.1 + 0.4; else G.py = y1 + 0.1 + 0.4;
    }
  }
  const solids = [];
  if (G.scene === 'home') { for (const x of [-4.0, -3.6]) solids.push([x, 1.25, 0.32]); for (const x of [3.6, 4.0]) solids.push([x, 1.3, 0.32]); for (const x of [2.1, 2.6]) solids.push([x, 1.12, 0.3]); solids.push([0.2, -0.4, 0.3]); if (partyNow() && !G.sitting) for (let x = -1.5; x <= 1.9; x += 0.4) solids.push([x, -0.35, 0.4]); }
  if (G.scene === 'farm') {
    solids.push([WELL[0], WELL[1] - 0.45, 0.55]);
    if (isSpring() && !Sp().monaegiDone && springDay() >= SPR.notice) for (const dx of [-0.45, 0, 0.45]) solids.push([SEEDBED[0] + dx, SEEDBED[1] + 0.2, 0.3]);
    // stumps and boulders near the player block the way (weeds don't)
    const pcx = Math.floor(G.px), pcy = Math.floor(G.py - 0.4);
    for (let dx = -1; dx <= 1; dx++) for (let dy = -1; dy <= 1; dy++) { const ch = debrisAt(pcx + dx, pcy + dy); if (ch === 'k' || ch === 'o') solids.push([pcx + dx + 0.5, pcy + dy + 0.3, 0.45]); }
    // gray thorns / reeds close the lanes that are not open yet (west: forest, east: lake, south: sunset hill)
    for (const e of MAP.exits) if (e.locked && !areaOpen(e.to)) {
      const [x0, y0, x1, y1] = exitRect(e), feet = G.py - 0.4;
      if (x1 >= MAPB.x1 - 0.1 && feet > y0 - 0.3 && feet < y1 + 0.3) G.px = Math.min(G.px, x0 - 0.35);
      if (x0 <= MAPB.x0 + 0.1 && feet > y0 - 0.3 && feet < y1 + 0.3) G.px = Math.max(G.px, x1 + 0.35);
      if (y0 <= MAPB.y0 + 0.1 && G.px > x0 - 0.2 && G.px < x1 + 0.2) G.py = Math.max(G.py, y1 + 0.75);
    }
  }
  if (G.scene === 'market' && isMarketDay(G.day)) { FAIR_STALLS.forEach(([x, y, r]) => { for (let dx = -r + 0.25; dx <= r - 0.25; dx += 0.5) solids.push([x + dx, y + 0.3, 0.3]); }); solids.push([HAGGLER[0], HAGGLER[1] - 0.4, 0.3]); }
  if (G.scene === 'market') { solids.push([-4.2, -2.35, 0.35]); for (const dx of [-0.45, 0, 0.45]) solids.push([TAP[0] + 0.05 + dx, TAP[1] + 0.2, 0.3]);
    for (let x = 5.6; x <= 8.2; x += 0.5) for (const y of [-0.9, -1.5, -2.1, -2.55]) solids.push([x, y, 0.45]);   // the village hall (K-3)
    for (const ch of CHORES) if (ch.scene === 'market' && !['freezer', 'weeds', 'sprout', 'sendoff', 'closed'].includes(ch.id) && (choreOpen(ch) || kept(ch))) solids.push([ch.x, ch.y + 0.15, 0.4]); }
  if (G.scene === 'farm' && w2On()) { if (W2().rolled) solids.push([SNOW_AT[0], SNOW_AT[1] + 0.15, 0.35]); if (w2PotOut()) for (const dx of [-0.3, 0.3]) solids.push([YPOT[0] + dx, YPOT[1] + 0.2, 0.35]); if (w2ServeNow()) for (const dx of [-0.7, 0, 0.7]) solids.push([YTABLE[0] + dx, YTABLE[1] + 0.25, 0.35]); if (w2Daljip()) solids.push([DALJIP[0], DALJIP[1] + 0.2, 0.6]); }
  if (!G.sitting) for (const v of VILLAGERS) if (vIn(v) && !sittingOut(v) && !v.atSpot) solids.push([v.x, v.y - 0.4, 0.25]);
  const fx = G.px, fy = G.py - 0.4;
  for (const [x, y, r] of solids) { const d = Math.hypot(fx - x, fy - y); if (d < r && d > 0) { G.px += (fx - x) / d * (r - d); G.py += (fy - y) / d * (r - d); } }
}
function updateStars(dt) {
  for (let i = G.stars.length - 1; i >= 0; i--) {
    const s = G.stars[i]; if (s.fall > 0) { const d = Math.min(s.fall, dt * 6); s.fall -= d; s.y -= d; continue; }
    if (near(s.x, s.y, 0.7)) { G.stars.splice(i, 1); add('Star Fragment'); S().starsTonight++; S().starsTotal++; report('star'); toast(`You caught a Star Fragment! (${S().starsTonight}/10 tonight)`); }
  }
  if (S().starsTonight + G.stars.length >= 10 || G.stars.length >= 3) return;
  G.starTimer -= dt; if (G.starTimer > 0) return; G.starTimer = 2 + Math.random() * 2;
  const x = -7.9 + Math.random() * 15.8, y = -4.3 + Math.random() * 2.8; G.stars.push({ x, y: y + 4, fall: 4 });
}
function clearPressed() { for (const k in pressed) delete pressed[k]; }

// ------------------------------------------------------------------ render
function daylight(h) { if (h >= 24 || h < 4) return 0; if (h < 7) return (h - 4) / 3; if (h < 17) return 1; if (h < 21) return 1 - (h - 17) / 4; return 0; }
// ------------------------------------------------------------------ S-1/S-2: sound (same rules as SoundRules.cs)
const SND = { ctx: null, buf: {}, on: true, music: null, musicId: undefined, amb: {}, next: 20, roosterDay: -1, test: null };
function sndInit() {
  if (SND.ctx) return;
  try {
    const C = window.AudioContext || window.webkitAudioContext; SND.ctx = new C();
    SND.master = SND.ctx.createGain(); SND.master.connect(SND.ctx.destination);
    SND.mus = SND.ctx.createGain(); SND.mus.gain.value = 0.7; SND.mus.connect(SND.master);
    SND.fx = SND.ctx.createGain(); SND.fx.gain.value = 0.8; SND.fx.connect(SND.master);
    for (const a of ['amb_wind_winter', 'amb_night', 'amb_fire', 'amb_frogs', 'amb_creek', 'amb_rain', 'amb_cicada']) sndLoop(a).then(n => { SND.amb[a] = n; });
  } catch (e) { SND.ctx = null; }
}
function sndBuf(name) {
  if (!SND.ctx || !AUDIO[name]) return Promise.resolve(null);
  if (!SND.buf[name]) {
    const bin = atob(AUDIO[name].split(',')[1]), arr = new Uint8Array(bin.length);
    for (let i = 0; i < bin.length; i++) arr[i] = bin.charCodeAt(i);
    SND.buf[name] = new Promise(res => SND.ctx.decodeAudioData(arr.buffer, res, () => res(null)));
  }
  return SND.buf[name];
}
function sfx(name, vol = 1, jitter = 0.06) {
  if (!SND.ctx || !SND.on) return;
  sndBuf(name).then(b => { if (!b) return; const s = SND.ctx.createBufferSource(), g = SND.ctx.createGain(); s.buffer = b; s.playbackRate.value = 1 + (Math.random() - 0.5) * 2 * jitter; g.gain.value = vol; s.connect(g).connect(SND.fx); s.start(); });
}
async function sndLoop(name, out = null, when = 0) {
  const b = await sndBuf(name); if (!b) return null;
  const s = SND.ctx.createBufferSource(), g = SND.ctx.createGain(); s.buffer = b; s.loop = true; g.gain.value = 0;
  s.connect(g).connect(out || SND.fx); s.start(when || SND.ctx.currentTime); return { s, g };
}
const smoothstep = x => { x = Math.max(0, Math.min(1, x)); return x * x * (3 - 2 * x); };
function musicPiece(hour) {
  if (panel && (panel.kind === 'demoEnd' || panel.kind === 'credits')) return 'spring';
  if (screen && (screen.kind === 'title' || screen.kind === 'opening')) return 'title';
  if (G.scene === 'farm' && S().season === 0 && (gathering() && !Rt().boreumDone || w2Night() || w2Fire())) return 'boreum';
  if (hour >= 19 || hour < 6) return null;
  if (G.scene === 'market') return 'market';
  if (G.scene === 'farm' || G.scene === 'home') return 'farm';
  return null;
}
const LAYERS = { farm: 3, market: 2 };
function musicLevel(id, hour, indoors) {
  if (!id) return 0; if (id === 'title' || id === 'spring' || id === 'boreum') return 1;
  const h = hour % 24; let k = h >= 18 && h < 19 ? 1 - (h - 18) : h >= 6 && h < 7 ? h - 6 : 1; return indoors ? k * 0.55 : k;
}
function layerVol(id, i, color, mday) {
  if (i === 0) return 1;
  if (id === 'farm') return i === 1 ? smoothstep((color - 0.18) / 0.14) : smoothstep((color - 0.36) / 0.12);
  if (id === 'market') return mday ? 1 : 0;
  return 0;
}
async function startPiece(id) {
  const n = LAYERS[id] || 1, names = n > 1 ? [...Array(n).keys()].map(i => `mus_${id}_${i}`) : [`mus_${id}`];
  const bufs = await Promise.all(names.map(sndBuf)); if (SND.musicId !== id) return;
  const at = SND.ctx.currentTime + 0.05, layers = [];
  for (const b of bufs) { if (!b) { layers.push(null); continue; } const s = SND.ctx.createBufferSource(), g = SND.ctx.createGain(); s.buffer = b; s.loop = true; g.gain.value = 0; s.connect(g).connect(SND.mus); s.start(at); layers.push({ s, g }); }
  SND.music = { id, layers };
}
function stopPiece(m) { if (!m) return; const t0 = SND.ctx.currentTime; for (const l of m.layers) if (l) { l.g.gain.setTargetAtTime(0, t0, 0.6); l.s.stop(t0 + 3); } }
function soundTick(dt) {
  if (!SND.ctx) return;
  const hour = G.hour + G.minute / 60, indoors = G.scene === 'home' || !!roomAt(G.px, G.py), outdoors = !!sc().outdoor && !indoors;
  const want = SND.test ? SND.test : musicPiece(hour);
  if (want !== SND.musicId) { SND.musicId = want; stopPiece(SND.music); SND.music = null; if (want) startPiece(want); }
  const t0 = SND.ctx.currentTime, color = color01(G.heart), mday = isMarketDay(G.day);
  if (SND.music) SND.music.layers.forEach((l, i) => { if (!l) return; const v = SND.on ? (SND.test ? 1 : musicLevel(SND.music.id, hour, indoors) * layerVol(SND.music.id, i, color, mday)) : 0; l.g.gain.setTargetAtTime(v, t0, 0.8); });
  // outdoor sounds
  const quiet = !SND.on || !!screen || (panel && (panel.kind === 'demoEnd' || panel.kind === 'credits')) || G.scene === 'hill' || !!SND.test, winter = S().season === 0, h = hour % 24, night = h >= 19 || h < 5;
  const wind = quiet || !winter || night ? 0 : outdoors ? (G.snowing ? 0.55 : 0.32) : indoors ? 0.08 : 0;
  const nightV = quiet || !night ? 0 : outdoors ? 0.45 : indoors ? 0.1 : 0;
  let fire = 0;
  if (!quiet && outdoors && G.scene === 'farm') {
    for (const l of nightLights()) if (l.flicker) { const r = l.r * 2.2, d = Math.hypot(G.px - l.x, G.py - l.y); fire = Math.max(fire, Math.max(0, 1 - d / r) * 0.7); }
  }
  const frogsV = quiet || !((isSpring() && Sp().watered) || isSummer()) || !(h >= 19.5 || h < 4) ? 0 : outdoors ? 0.5 : indoors ? 0.12 : 0;   // F-1
  const cd = Math.max(0, Math.abs(G.py + 9.5) - 0.5), creekV = quiet || !outdoors || G.scene !== 'market' ? 0 : Math.max(0, 1 - cd / 6) * 0.55 * (winter ? 0.2 : 1);   // V-1
  const rainV = quiet || !G.raining ? 0 : outdoors ? 0.5 : indoors ? 0.2 : 0, cicadaV = quiet || G.raining || !isSummer() || sumDay() <= SUMR.rainUntil || h < 8 || h >= 18.5 ? 0 : outdoors ? 0.32 : indoors ? 0.08 : 0;   // F-2a
  for (const [k, v] of [['amb_wind_winter', wind], ['amb_night', nightV], ['amb_fire', fire], ['amb_frogs', frogsV], ['amb_creek', creekV], ['amb_rain', rainV], ['amb_cicada', cicadaV]]) if (SND.amb[k]) SND.amb[k].g.gain.setTargetAtTime(v, t0, 1.2);
  if (quiet) return;
  if (G.day !== SND.roosterDay && hour >= 6.05 && hour < 7) { SND.roosterDay = G.day; sfx('rooster', indoors ? 0.5 : 0.85, 0.03); }
  SND.next -= dt;
  if (SND.next <= 0) { SND.next = 25 + Math.random() * 35; const r = Math.random();
    if (outdoors && isSpring() && h >= 8 && h < 17 && r >= 0.6) sfx('lark', 0.8, 0.05);
    else if (outdoors && h >= 6 && h < 10 && r < 0.6) sfx('magpie', 0.8, 0.05); else if (outdoors && night && r < 0.5) sfx('dog_far', 0.8, 0.05); }
}
// ------------------------------------------------------------------ N-1: night (same as NightCurve.cs + NightLight.cs)
const NIGHT_A = 0.58;
const NIGHT_KEYS = [
  [0, .06, .08, .20, NIGHT_A], [4, .06, .08, .20, NIGHT_A], [5, .20, .24, .46, .38], [6, .95, .72, .58, .10], [6.75, 1, .85, .70, 0],
  [16.5, 1, .62, .30, 0], [17.5, 1, .55, .25, .11], [18.5, .86, .38, .30, .19], [19.25, .34, .28, .50, .31], [20.25, .12, .14, .34, .46],
  [21, .06, .08, .20, NIGHT_A], [24, .06, .08, .20, NIGHT_A]];
const smooth01 = t => { t = Math.max(0, Math.min(1, t)); return t * t * (3 - 2 * t); };
function nightness(hour) { const h = ((hour % 24) + 24) % 24; if (h >= 20.5 || h < 4.5) return 1; if (h >= 18) return smooth01((h - 18) / 2.5); if (h >= 6.5) return 0; return 1 - smooth01((h - 4.5) / 2); }
const eveningHour = h => h <= 13 || h >= 24 ? h : Math.min(23.99, h + [1.25, 0, 0, 0.5][S().season] * smooth01((h - 13) / 2));   // winter and autumn get dark earlier (NightCurve.Evening)
function nightSample(hour, weather, moon) {
  const h = ((hour % 24) + 24) % 24; let i = 0; while (i < NIGHT_KEYS.length - 2 && h >= NIGHT_KEYS[i + 1][0]) i++;
  const A = NIGHT_KEYS[i], B = NIGHT_KEYS[i + 1], t = smooth01((h - A[0]) / (B[0] - A[0]));
  let [r, g, b, a] = [1, 2, 3, 4].map(k => A[k] + (B[k] - A[k]) * t); const n = nightness(hour);
  if (weather) a *= 1 + 0.12 * n;
  if (moon) { a *= 1 - 0.08 * n; r += (0.10 - r) * n; g += (0.15 - g) * n; b += (0.34 - b) * n; }
  return [r, g, b, Math.min(0.68, a)];
}
const nightBand = l => l <= 0 ? 0 : l >= 1 ? 1 : Math.round(l * 6) / 6;
const WINDOW_C = [1, .74, .40], LAMP_C = [1, .90, .62], FIRE_C = [1, .56, .22];
function poleLamps(add, head, ground) {
  add(head[0], head[1], 0.6, 0.95, LAMP_C);
  add(head[0] + (ground[0] - head[0]) * 0.62, head[1] + (ground[1] - head[1]) * 0.62, 2.0, 0.45, LAMP_C);
  add(ground[0], ground[1] + 0.3, 1.5, 0.32, LAMP_C);
}
function nightLights() {
  const L = [], add = (x, y, r, i, col, flicker = 0, seed = 0) => L.push({ x, y, r, i, col, flicker, seed });
  if (G.scene === 'farm') {
    add(DOOR[0] + 0.03, DOOR[1] + 1.30, 1.25, 0.85, WINDOW_C); add(DOOR[0] - 1.32, DOOR[1] + 1.36, 0.8, 0.7, WINDOW_C);
    add(DOOR[0] + 1.36, DOOR[1] + 1.36, 0.8, 0.7, WINDOW_C); add(DOOR[0], DOOR[1] - 0.1, 2.0, 0.32, WINDOW_C);
    MAP.rows.forEach((row, r) => [...row].forEach((ch, c) => { if (ch === '|') poleLamps(add,
      [MAP.originX + (c * 32 + 10) / 32, MAP.originY - (r * 32 - 38) / 32], [MAP.originX + (c * 32 + 10) / 32, MAP.originY - (r * 32 + 30) / 32]); }));
    if (Jg().fireToday) add(AGUNGI[0], AGUNGI[1] + 0.3, 1.7, 0.95, FIRE_C, 0.12, 1);
    const r = Rt(), burning = w2On() ? (w2Daljip() || '').startsWith('daljip_fire') : r.boreumDone ? (S().season === 0 && G.hour >= 19 && G.day <= r.boreumDay + 1) : r.lit;
    if (burning) add(DALJIP[0], DALJIP[1] + 1.1, 4.2, 1.25, FIRE_C, 0.10, 2);
  }
  if (G.scene === 'market') {
    add(-6.07, 2.70, 1.3, 0.72, WINDOW_C); add(-1.39, 2.90, 1.0, 0.66, WINDOW_C); add(7.51, 2.90, 1.15, 0.74, WINDOW_C); add(7.20, -2.27, 1.15, 0.74, WINDOW_C);
    add(-6.07, 1.55, 1.5, 0.28, WINDOW_C); add(-1.39, 1.75, 1.3, 0.26, WINDOW_C); add(7.51, 1.75, 1.4, 0.28, WINDOW_C); add(7.20, -3.35, 1.4, 0.28, WINDOW_C);
    poleLamps(add, [-4.13, 3.83], [-4.13, 1.70]);
    const lp = VANCHOR('lampGround', [21.7, -0.25]), bl = VANCHOR('busLight', [-1.6, -5.65]);   // V-1: the lane's lamp, the bus-stop bulb
    poleLamps(add, [lp[0] - 0.19, lp[1] + 2.125], [lp[0] - 0.19, lp[1]]);
    if (houseLit()) add(HOUSE_LIT[0], HOUSE_LIT[1] + 0.3, 3.0, 0.75, WINDOW_C);   // F-3a: one night of light
    add(bl[0], bl[1], 0.5, 0.9, LAMP_C); add(bl[0], bl[1] - 1.0, 1.6, 0.3, LAMP_C);
  }
  if (jwibul) { const a = jwibul.t * 9; add(G.px + Math.cos(a) * 0.75, G.py + 0.1 + Math.sin(a) * 0.75, 1.3, Math.min(1, (2.6 - jwibul.t) * 2), FIRE_C, 0.15, 3); }
  return L;
}
const NIGHTCV = document.createElement('canvas');
let NIGHT_DIM = 0;   // how dark the outdoors is right now (snow and rain dim with it)
function drawNight(c) {
  NIGHT_DIM = 0;
  const hour = eveningHour(G.hour + G.minute / 60), night = nightness(hour), s = sc();
  const indoors = G.scene === 'home' || !!roomAt(G.px, G.py);
  if (indoors) { if (night > 0) { c.fillStyle = `rgba(255,184,107,${(0.10 * night).toFixed(3)})`; c.fillRect(0, 0, CW, CH); } return; }
  if (!s.outdoor) return;
  const r0 = Rt(), moon = r0.boreumDay > 0 && G.day === r0.boreumDay && G.hour >= 17 || houseLit();
  const [nr, ng, nb, a] = nightSample(hour, G.raining || G.snowing, moon);
  NIGHT_DIM = a;
  if (a <= 0.003) return;
  const T = 16, step = 1 / T, W = Math.ceil(s.ww * T) + 2, H = Math.ceil(s.wh * T) + 2;
  const ox = Math.floor((s.cx - s.ww / 2) / step) * step - step, oy = Math.floor((s.cy - s.wh / 2) / step) * step - step;
  const light = new Float32Array(W * H), tw = new Float32Array(W * H), wr = new Float32Array(W * H), wg = new Float32Array(W * H), wb = new Float32Array(W * H);
  const splat = (x, y, rad, inten, col, tint) => {
    if (inten <= 0) return;
    const x0 = Math.max(0, Math.floor((x - rad - ox) / step)), x1 = Math.min(W - 1, Math.ceil((x + rad - ox) / step));
    const y0 = Math.max(0, Math.floor((y - rad - oy) / step)), y1 = Math.min(H - 1, Math.ceil((y + rad - oy) / step));
    for (let j = y0; j <= y1; j++) { const dy = (oy + (j + 0.5) * step - y) / rad;
      for (let i = x0; i <= x1; i++) { const dx = (ox + (i + 0.5) * step - x) / rad, t = dx * dx + dy * dy; if (t >= 1) continue;
        const v = (1 - t) * (1 - t) * inten, k = (H - 1 - j) * W + i; light[k] += v;   // image rows run top-down
        const q = v * tint; tw[k] += q; wr[k] += q * col[0]; wg[k] += q * col[1]; wb[k] += q * col[2]; } }
  };
  splat(G.px, G.py + 0.35, 1.9, 0.34, [1, 1, 1], 0);   // a faint light around the player
  const now = performance.now() / 1000;
  for (const l of nightLights()) {
    const f = l.flicker ? 1 + l.flicker * (Math.sin(now * 7.3 + l.seed * 5) * 0.6 + Math.sin(now * 12.9 + l.seed) * 0.4) : 1;
    splat(l.x, l.y, l.r * f, l.i * night, l.col, 1);
  }
  NIGHTCV.width = W; NIGHTCV.height = H; const nc = NIGHTCV.getContext('2d'), img = nc.createImageData(W, H), d = img.data;
  for (let k = 0; k < W * H; k++) {
    const l = nightBand(Math.min(1, light[k])); let warm = 0, r = 0, g = 0, b = 0;
    if (tw[k] > 0) { r = wr[k] / tw[k]; g = wg[k] / tw[k]; b = wb[k] / tw[k]; warm = nightBand(Math.min(1, tw[k])) * 0.48 * night; }
    const dark = a * (1 - l), oa = dark + warm; if (oa <= 0.0001) continue;
    d[k * 4] = (nr * dark + r * warm) / oa * 255; d[k * 4 + 1] = (ng * dark + g * warm) / oa * 255; d[k * 4 + 2] = (nb * dark + b * warm) / oa * 255; d[k * 4 + 3] = Math.min(1, oa) * 255;
  }
  nc.putImageData(img, 0, 0);
  const [sx, sy] = toScreen(ox, oy + H * step);
  c.imageSmoothingEnabled = false; c.drawImage(NIGHTCV, sx, sy, W * step * ux(), H * step * uy());
}
// the camera follows the player inside the map and never shows past its edges (snapped to the art's pixel grid)
function updateCamera() {
  const s = sc(), b = s.bounds(); const hw = s.ww / 2, hh = s.wh / 2;
  const clamp = (v, a, b2) => Math.max(a, Math.min(b2, v));
  s.cx = Math.round(clamp(G.px, b.x0 + hw, b.x1 - hw) * 32) / 32;
  s.cy = Math.round(clamp(G.py, b.y0 + hh, b.y1 - hh) * 32) / 32;
}
// fireflies over a clear lake on summer nights (drawn above the night shade, they glow)
function drawFireflies(c) {
  const h = G.hour + G.minute / 60;
  if (!(lakeClear() && (h >= 20 || h < 4) && S().season !== 0)) return;
  const t = performance.now() / 1000, mid = [(LAKB.x0 + LAKB.x1) / 2, (LAKB.y0 + LAKB.y1) / 2];
  for (let i = 0; i < 16; i++) {
    const fx = mid[0] - 9 + (i * 37 % 18) + Math.sin(t * 0.35 + i * 1.7) * 1.2, fy = mid[1] - 5 + (i * 23 % 10) + Math.sin(t * 0.45 + i) * 0.8;
    sprite(c, 'World/firefly', fx, fy, 1, 'center', false, 0.6 + 0.4 * Math.sin(t * 3 + i));
  }
}
// the gray forest, with colour shown only through the round masks of restored clearings (all of it once the tree wakes)
const maskCanvas = document.createElement('canvas'); maskCanvas.width = CW; maskCanvas.height = CH; const mctx = maskCanvas.getContext('2d');
function drawMaskedGround(c, b, grayKey, colorKey, masks, full) {
  const mid = [(b.x0 + b.x1) / 2, (b.y0 + b.y1) / 2];
  sprite(c, grayKey, mid[0], mid[1]);
  if (full) { sprite(c, colorKey, mid[0], mid[1]); return; }
  if (!masks.length) return;
  mctx.globalCompositeOperation = 'source-over'; mctx.clearRect(0, 0, CW, CH);
  for (const [key, x, y] of masks) sprite(mctx, key, x, y);
  mctx.globalCompositeOperation = 'source-in'; sprite(mctx, colorKey, mid[0], mid[1]); mctx.globalCompositeOperation = 'source-over';
  c.drawImage(maskCanvas, 0, 0);
}
function drawHillGround(c) {
  const h = Hl();
  drawMaskedGround(c, HILB, sc().bg(), 'World/bg_hill_' + seasonKey(), HTREES.filter((t, i) => h.tree[i] >= 2).map(([x, y]) => ['World/forest_mask', x + 0.5, y + 1.2]), hillRevived() === 6);
}
function drawLakeGround(c) {
  const z = lakeZones();
  drawMaskedGround(c, LAKB, sc().bg(), 'World/bg_lake_' + seasonKey(), LAKE.zones.slice(0, z).map(m => ['World/lake_mask_' + m.size, m.x, m.y]), lakeClear());
}
function drawForestGround(c) {
  const mid = [(FORB.x0 + FORB.x1) / 2, (FORB.y0 + FORB.y1) / 2], color = 'World/bg_forest_' + seasonKey();
  sprite(c, sc().bg(), mid[0], mid[1]);
  const f = F();
  if (f.treeAwake) { sprite(c, color, mid[0], mid[1]); return; }
  if (!f.sapling.some(s => s >= 3)) return;
  mctx.globalCompositeOperation = 'source-over'; mctx.clearRect(0, 0, CW, CH);
  FSPOTS.forEach(([x, y], i) => { if (f.sapling[i] >= 3) sprite(mctx, 'World/forest_mask', x + 0.5, y + 0.5); });
  mctx.globalCompositeOperation = 'source-in'; sprite(mctx, color, mid[0], mid[1]); mctx.globalCompositeOperation = 'source-over';
  c.drawImage(maskCanvas, 0, 0);
}
const seasonal = base => IMG[`World/${base}_${seasonKey()}`] ? `World/${base}_${seasonKey()}` : `World/${base}`;
function renderWorld() {
  const c = wctx; c.clearRect(0, 0, CW, CH);
  if (sc().map) {
    updateCamera();
    if (G.scene === 'forest') drawForestGround(c);
    else if (G.scene === 'lake') drawLakeGround(c);
    else if (G.scene === 'sunset') drawHillGround(c);
    else if (G.scene === 'market') { sprite(c, sc().bg(), VCENTER[0], VCENTER[1]); if (isMarketDay(G.day) && IMG['World/market_fair']) sprite(c, 'World/market_fair', 0.09, -0.08); }   // V-1
    else { sprite(c, sc().bg(), (MAPB.x0 + MAPB.x1) / 2, (MAPB.y0 + MAPB.y1) / 2); const po = G.scene === 'farm' && paddyOverlay(); if (po) sprite(c, po, (MAPB.x0 + MAPB.x1) / 2, (MAPB.y0 + MAPB.y1) / 2); }   // F-1: paddy water / rice
  } else {
    const bg = IMG[sc().bg()] || IMG['World/bg_farm']; if (bg) c.drawImage(bg, 0, 0, CW, CH);
    if (G.scene === 'market' && !roomAt(G.px, G.py) && isMarketDay(G.day) && IMG['World/market_fair']) c.drawImage(IMG['World/market_fair'], 0, 0, CW, CH);   // market-day stalls
  }
  const draws = [];  // [sortY, fn]
  if (G.scene === 'farm') {
    for (const k in G.tiles) { const [x, y] = k.split(',').map(Number); const key = G.tiles[k].wet ? 'Tiles/tilled_wet' : 'Tiles/tilled';
      const [sx, sy] = toScreen(x, y + 1); if (sx < -64 || sy < -64 || sx > CW || sy > CH) continue; c.drawImage(IMG[key], Math.round(sx), Math.round(sy), 64, 64); }
    for (const p of PLOTS) {                     // hardened plots (gray crust), resting plots (straw on empty ridges)
      const open = plotOpen(p), rest = open && plotRested(p); if (open && !rest) continue;
      for (let x = p.x0; x <= p.x1; x++) for (let y = p.y0; y <= p.y1; y++) {
        if (rest && cropAt(x, y)) continue;
        const key = open ? 'World/plot_straw_' + (((x * 5 + y * 11) % 3 + 3) % 3) : 'World/plot_hard_' + (((x * 7 + y * 13) % 3 + 3) % 3) + (G.story.season === 0 ? '_winter' : '');
        const [sx, sy] = toScreen(x, y + 1); if (sx < -64 || sy < -64 || sx > CW || sy > CH) continue; c.drawImage(IMG[key], Math.round(sx), Math.round(sy), 64, 64);
      }
    }
    for (const [x, y, ch] of MAPCELLS) {
      if (!isDebris(ch) || debrisCleared(x, y)) continue;
      const k = x + ',' + y, p = debrisPunch[k] || 0;
      draws.push([y + 0.1, () => sprite(c, seasonal(debrisKey(ch, x, y)), x + 0.5, y + 0.03, 1 + Math.sin(p * Math.PI) * 0.12, 'bottom')]);
    }
    for (const e of MAP.exits) if (e.locked) {
      const [x0, y0, x1, y1] = exitRect(e), w = 56 / 32, h = 52 / 32;
      const tx = Math.max(MAPB.x0 + w / 2 - 0.3, Math.min(MAPB.x1 - w / 2 + 0.3, (x0 + x1) / 2)), ty = Math.max(MAPB.y0 + h / 2, Math.min(MAPB.y1 - h / 2, (y0 + y1) / 2));
      const art = areaOpen(e.to) ? (e.openArt || 'flower_arch') : (e.art || 'thorns');   // the season turns thorns into an arch, gray reeds green
      draws.push([ty - h / 2, () => sprite(c, seasonal(art), tx, ty)]);
      // gray fog past a lane that isn't open yet; once it opens, the fog lifts the first time you come near
      if (!REGIONS[e.to]) continue;
      const key = 'fog_lifted_' + e.to.toLowerCase(), open = areaOpen(e.to);
      if (open && unlocked(key) && !G.fogLift?.[e.to]) continue;
      const cx = (x0 + x1) / 2, cy = (y0 + y1) / 2, mx = (MAPB.x0 + MAPB.x1) / 2, my = (MAPB.y0 + MAPB.y1) / 2;
      const d = Math.hypot(cx - mx, cy - my) || 1, ox = cx + (cx - mx) / d * 0.8, oy = cy + (cy - my) / d * 0.8;
      let lift = 0;
      if (open) {
        G.fogLift = G.fogLift || {};
        if (G.fogLift[e.to] === undefined && Math.hypot(G.px - ox, G.py - oy) < 9) { G.fogLift[e.to] = 0; unlock(key); }
        if (G.fogLift[e.to] !== undefined) { G.fogLift[e.to] += 1 / 60; lift = G.fogLift[e.to] / 3.5; if (lift >= 1) { delete G.fogLift[e.to]; continue; } }
      }
      const alpha = Math.round((1 - lift) * 4) / 4, t = performance.now() / 1000;
      [[-1.3, 0.4], [1.0, -0.3], [0.1, 1.1]].forEach(([fx, fy], i) => {
        const px = Math.max(MAPB.x0 + 1.2, Math.min(MAPB.x1 - 1.2, ox + fx)) + Math.round(Math.sin(t * 0.25 + i * 1.9) * 0.35 * 32) / 32;
        const py = Math.max(MAPB.y0 + 0.6, Math.min(MAPB.y1 - 0.6, oy + fy)) + lift * (1.2 + i * 0.4);
        draws.push([-999, () => sprite(c, i % 2 ? 'World/fog_bank_2' : 'World/fog_bank', px, py, 1, 'center', false, alpha)]);
      });
    }
    for (const k in G.crops) {
      const cr = G.crops[k]; const [x, y] = k.split(',').map(Number); const def = CROPS[cr.id];
      const stage = mature(cr) ? 3 : Math.min(2, Math.floor(cr.days * 3 / def.days));
      draws.push([y + 0.5, () => { c.save(); if (!cr.watered && !mature(cr)) c.filter = 'brightness(0.8)'; if (cr.blessed) c.filter = 'sepia(0.6) saturate(2) brightness(1.15)';
        sprite(c, `Crops/${cr.id}_${stage}`, x + 0.5, y + 0.5); c.restore(); }]);
    }
    const seasonalTree = G.story.season === 0 ? 'World/tree_winter' : G.story.season === 3 ? 'World/tree_autumn' : 'World/tree';
    for (const ob of objectsFor('farm')) {
      if (ob.kind === 'tree') draws.push([ob.y - 0.35, () => sprite(c, seasonalTree, ob.x, ob.y - 0.35, 1, 'bottom')]);
      if (ob.kind === 'rock') draws.push([ob.y, () => sprite(c, G.story.season === 0 ? 'World/rock_winter' : 'World/rock', ob.x, ob.y)]);
      if (ob.kind === 'apple') draws.push([ob.y, () => sprite(c, 'World/apple_ground', ob.x, ob.y)]);
    }
    draws.push([WELL[1] - 0.6, () => sprite(c, G.story.season === 0 ? 'World/well_winter' : 'World/well', WELL[0], WELL[1])]);
    if (isSpring()) {   // F-1: seedbed, sluice, rice-planting line
      if (!Sp().monaegiDone && springDay() >= SPR.notice) draws.push([SEEDBED[1], () => sprite(c, 'World/seedbed_' + seedStage(), SEEDBED[0], SEEDBED[1], 1, 'bottom')]);
      draws.push([-998, () => sprite(c, 'World/sluice', SLUICE[0], SLUICE[1], 1, 'bottom')]);
      if (monaegiNow()) {
        draws.push([-997, () => sprite(c, 'World/monaegi_line', PLANT_AT[0], PLANT_AT[1] - 1.55, 1, 'bottom')]);
        for (let i = 0; i < Sp().planted; i++) draws.push([-996, () => sprite(c, 'World/rice_tuft', PLANT_AT[0] - 1.5 + i * 0.6, PLANT_AT[1] - 1.25, 1, 'bottom')]);
        SPRING_CROWD.forEach((id, i) => { if (villagerProgress(id).met) draws.push([PLANT_AT[1] + PLANT_CROWD_AT[i][1], () => sprite(c, vFace(id), PLANT_AT[0] + PLANT_CROWD_AT[i][0], PLANT_AT[1] + PLANT_CROWD_AT[i][1] + 0.45)]); });
      }
    }
    draws.push([CHEST[1] - 0.4, () => sprite(c, G.story.season === 0 ? 'World/storage_box_winter' : 'World/storage_box', CHEST[0], CHEST[1])]);
    draws.push([COMPOST[1] - 0.5, () => sprite(c, 'World/compost_heap', COMPOST[0], COMPOST[1] - 0.5, 1, 'bottom')]);
    { const j = Jg(), w = G.story.season === 0 ? '_winter' : '';
      draws.push([AGUNGI[1], () => sprite(c, j.fireToday ? 'World/agungi_fire' : 'World/agungi', AGUNGI[0], AGUNGI[1], 1, 'bottom')]);
      const rk = !j.hung.length ? 'meju_rack' : j.hung.some(d => G.day >= d) ? 'meju_rack_dried' : 'meju_rack_fresh';
      draws.push([MEJURACK[1], () => sprite(c, 'World/' + rk + w, MEJURACK[0], MEJURACK[1], 1, 'bottom')]);
      if (j.lidsOpen) draws.push([-998, () => sprite(c, 'World/jangdok_open', JANGDOK[0], JANGDOK[1], 1, 'bottom')]);
      j.jars.forEach((x, i) => { if (x.oiji && x.start >= 0) draws.push([-997, () => sprite(c, 'World/oiji_stone', JANGDOK[0] + [-0.69, 0.03, 0.73][i], JANGDOK[1] + [1.24, 1.31, 1.21][i], 1, 'bottom')]); }); }
    if (starVineOpen()) draws.push([LADDER[1] - 1.1, () => sprite(c, 'World/star_ladder', LADDER[0], LADDER[1])]);
  }
  if (G.scene === 'home') homeDraws(c, draws);
  summerDraws(c, draws); autumnDraws(c, draws); w2Draws(c, draws);   // F-2a, F-3a
  if (G.scene === 'lake') {   // F-2b
    if (minaAtSteps()) draws.push([LSTEPS[1] + 0.3, () => sprite(c, vFace('mina'), LSTEPS[0] + 0.9, LSTEPS[1] + 0.75)]);
    if (VILLAGERS.some(v => v.es === 'lake' && vIn(v))) draws.push([LBENCH[1] - 0.5, () => sprite(c, 'World/chore_postbike', LBENCH[0] + 2, LBENCH[1] - 0.5, 1, 'bottom')]);
  }
  if (G.scene === 'lake') {
    for (const [x, y, item] of Lk().forage) draws.push([y + 0.3, () => sprite(c, 'World/' + item.toLowerCase().replace(/ /g, '_') + '_ground', x + 0.5, y + 0.4)]);
  }
  if (G.scene === 'forest') {
    const f = F();
    draws.push([FTREE[1] + 0.2, () => sprite(c, f.treeAwake ? 'World/old_tree_awake' : 'World/old_tree_sleep', FTREE[0], FTREE[1], 1, 'bottom')]);
    FSPOTS.forEach(([x, y], i) => {
      const st = f.sapling[i];
      draws.push([y + 0.2, () => { c.save(); if (st >= 0 && st < 3 && !f.watered[i]) c.filter = 'brightness(0.82)'; sprite(c, st < 0 ? 'World/sapling_spot' : 'World/sapling_' + st, x + 0.5, y + 0.05, 1, 'bottom'); c.restore(); }]);
    });
    for (const [x, y, ch] of FCELLS) if (ch === 'L' && !debrisCleared(x, y)) {
      const p = debrisPunch[x + ',' + y] || 0;
      draws.push([y + 0.1, () => sprite(c, seasonal('forest_log'), x + 0.5, y + 0.03, 1 + Math.sin(p * Math.PI) * 0.12, 'bottom')]);
    }
    for (const [x, y, item] of f.forage) draws.push([y + 0.3, () => sprite(c, 'World/' + item.toLowerCase().replace(/ /g, '_') + '_ground', x + 0.5, y + 0.4)]);
    if (samjitNow()) {   // F-1: Samjitnal by the spring
      draws.push([FSEAT[1] + 0.15, () => sprite(c, 'World/hwajeon_lid', FSEAT[0] - 1.1, FSEAT[1] + 0.15, 1, 'bottom')]);
      SPRING_CROWD.forEach((id, i) => { if (villagerProgress(id).met) draws.push([FSEAT[1] + SAMJIT_AT[i][1], () => sprite(c, vFace(id), FSEAT[0] + SAMJIT_AT[i][0], FSEAT[1] + SAMJIT_AT[i][1] + 0.45)]); });
    }
  }
  if (G.scene === 'sunset') {
    const h = Hl();
    HTREES.forEach(([x, y, k], i) => {
      const t = h.tree[i], key = t === 0 ? 'orchard_gray' : t === 1 ? 'orchard_pruned' : `orchard_${KIND[k]}_${hasFruit(i) ? 'fruit' : 'bare'}`;
      draws.push([y + 0.1, () => sprite(c, seasonal(key), x + 0.5, y + 0.05, 1, 'bottom')]);
    });
    const rk = h.drying.length === 0 ? 'drying_rack_empty' : h.drying.some(d => G.day >= d) ? 'drying_rack_dried' : 'drying_rack_hung';
    draws.push([HRACK[1] - 0.5, () => sprite(c, 'World/' + rk, HRACK[0], HRACK[1] - 0.45, 1, 'bottom')]);
  }
  if (G.scene === 'farm' && unlocked('ending_seen')) draws.push([COTTAGE[1], () => sprite(c, seasonal('cottage_color'), COTTAGE[0], COTTAGE[1], 1, 'bottom')]);
  if (G.scene === 'farm') { const tg = guideTarget(guideStep()); if (tg) { const bob = Math.round(Math.abs(Math.sin(performance.now() / 333)) * 4) / 32; draws.push([-1000, () => sprite(c, 'World/guide_arrow', tg[0], tg[1] + bob)]); } }
  // H-1: the bedding, the wardrobe and the table are part of the room picture
  if (G.scene === 'market') {
    draws.push([STORE_KEEPER[1], () => sprite(c, 'World/merchant', STORE_KEEPER[0], STORE_KEEPER[1])]);   // H-2: the auntie behind her counter, inside
    if (isMarketDay(G.day)) draws.push([HAGGLER[1], () => sprite(c, 'World/haggler', HAGGLER[0], HAGGLER[1])]);
    draws.push([-2.5, () => sprite(c, 'World/donation_box', -4.2, -2.0)]);
    draws.push([0, () => sprite(c, G.story.season === 0 ? 'World/exit_sign_winter' : 'World/exit_sign', -8.27, -0.05)]);
  }
  if (G.scene === 'hill') for (const s of G.stars) draws.push([s.y, () => sprite(c, 'Items/star_fragment', s.x, s.y, 0.5 * (1 + Math.sin(performance.now() / 160 + s.x) * 0.1))]);
  if (G.scene === 'market' && dongjiWindow() && !Rt().dongjiDone) draws.push([POT_AT[1], () => sprite(c, 'World/rite_pot', POT_AT[0], POT_AT[1], 1, 'bottom')]);
  if (G.scene === 'farm') {
    const r = Rt();
    if (r.dongjiDelivered.includes('gate') && S().season === 0 && !w2On()) draws.push([-997, () => sprite(c, 'World/rite_redbeans', GATE_AT[0], GATE_AT[1], 1, 'bottom')]);
    let dk = null; const fire = Math.floor(performance.now() / 160) % 2 ? 'World/daljip_fire_1' : 'World/daljip_fire_0';
    if (r.boreumDone) dk = S().season === 0 && !w2On() ? (G.hour >= 19 && G.day <= r.boreumDay + 1 ? fire : 'World/daljip_ash') : null;
    else if (r.lit) dk = fire;
    else if (boreumSched() && G.day >= r.boreumDay - RITE.notice) dk = daljipBuilt() ? 'World/daljip_built' : 'World/daljip_frame';
    if (dk) draws.push([DALJIP[1], () => sprite(c, dk, DALJIP[0], DALJIP[1], 1, 'bottom')]);
    if (gathering() && !r.boreumDone || byTheFire()) [['rosa', -1.5, -0.2], ['theo', 1.5, -0.1], ['mayor', -0.9, -0.95], ['mina', 0.95, -0.95]].forEach(([id, dx, dy]) =>
      draws.push([DALJIP[1] + dy, () => sprite(c, vFace(id), DALJIP[0] + dx, DALJIP[1] + dy + 0.45)]));
  }
  for (const v of VILLAGERS) if (vIn(v) && !(v.id === 'mina' && (gathering() || byTheFire()))) {
    const [vx, vy] = vPos(v);
    draws.push([vy - 0.45, () => {
      const k = 1 + Math.sin((v.pulse || 0) * Math.PI) * 0.15; sprite(c, villagerSprite(v), vx, vy, k);
      if (hasBubble(v) && !dialogue) sprite(c, 'World/bubble', vx + 0.19, vy + 0.62 + Math.sin(performance.now() / 250) * 0.03);
    }]);
  }
  if (G.scene === 'market' && shopClosed()) draws.push([SHOP_DOOR[1], () => sprite(c, 'World/closed_sign', SHOP_DOOR[0], SHOP_DOOR[1], 1, 'bottom')]);   // F-3b
  for (const ch of CHORES) if (ch.scene === G.scene && !choreOpen(ch) && kept(ch)) draws.push([ch.y, () => sprite(c, `World/kept_${ch.id}`, ch.x, ch.y, 1, 'bottom')]);
  for (const ch of CHORES) if (ch.scene === G.scene && choreOpen(ch)) {
    if (ch.g) { const o = VILLAGERS.find(x => x.id === ch.who), n = vNext(o); if (n?.guests && n.spot === ch.id && vReady(o) && isDay(G.hour) && !sumAway(ch.who)) n.guests.forEach((id, i) => draws.push([ch.y + ch.g[i][1], () => sprite(c, guestFace(id, true), ch.x + ch.g[i][0], ch.y + ch.g[i][1] + 0.45)])); }
    if (ch.f && !sumAway(ch.who) && waitingAt(VILLAGERS.find(x => x.id === ch.who), ch.id)) draws.push([ch.y + ch.f[1], () => sprite(c, vFace(ch.who), ch.x + ch.f[0], ch.y + ch.f[1] + 0.45)]);
    const w = VILLAGERS.find(x => x.id === ch.who), nc = vNext(w), working = villagerProgress(w.id).chore > 0 && nc?.spot === ch.id;
    if (ch.id === 'sled' && G.story.season !== 0 && !working) continue;
    draws.push([ch.y, () => sprite(c, `World/chore_${ch.id}${working ? '_on' : ''}`, ch.x, ch.y, 1, 'bottom')]);
  }
  if (G.scene !== 'haggle') {
    const frameIdx = G.step === 1 ? 1 : G.step === 3 ? 2 : 0;
    if (jwibul) for (let i = 0; i < 10; i++) { const a = jwibul.t * 9 - i * 0.22; draws.push([-900, () => sprite(c, 'World/jwibul_spark', G.px + Math.cos(a) * 0.75, G.py + 0.1 + Math.sin(a) * 0.75, 1, 'center', false, Math.max(0, 1 - i / 10) * Math.min(1, (2.6 - jwibul.t) * 2))]); }
    const pkey = G.sitting ? 'Player/player_sit' : act ? `Player/player_${act.kind}_${G.dir}_${act.t > 0.2 ? 0 : 1}` : `Player/player_${G.dir}_${frameIdx}`;
    draws.push([G.py - 0.45, () => sprite(c, pkey, G.px, G.py, 1, 'center', G.dir === 'side' && G.facingLeft)]);
    for (const f of fx) draws.push([-900, () => {
      const a = Math.round(Math.max(0, 1 - f.t / f.life) * 4) / 4;
      if (f.pop) { const h = 0.9 * (1 - Math.pow(1 - Math.min(1, f.t / f.life * 1.6), 2)); sprite(c, f.pop, f.x, f.y + Math.round(h * 32) / 32, 0.75, 'center', false, f.t / f.life < 0.6 ? 1 : a); return; }
      const [sx, sy] = toScreen(f.x, f.y), k = Math.max(1, Math.round(uy() / 32)) * 2;
      c.globalAlpha = a; c.fillStyle = f.col; c.fillRect(Math.round(sx), Math.round(sy), k, k); c.globalAlpha = 1;
    }]);
    if (G.spirit) draws.push([G.spirit.y - 0.3, () => sprite(c, 'Spirit/' + spiritForm(S().spirit), G.spirit.x, G.spirit.y, 1 + Math.sin(G.spirit.pulse * Math.PI) * 0.25, 'center', G.spirit.vx < -0.05)]);
  }
  draws.sort((a, b) => b[0] - a[0]).forEach(d => d[1]());
  // night
  if (G.scene !== 'haggle' && G.scene !== 'hill') drawNight(c);   // N-1: evening and night light
  if (G.scene === 'lake') drawFireflies(c);

  // seasons of the heart: the world's saturation follows Heart (UI layer is not affected)
  let sat = 1 + (-80 + 95 * color01(G.heart)) / 100;   // F-0: (heart - 10) / 90

  worldCanvas.style.filter = `saturate(${sat.toFixed(2)})`;
}

let particles = [];
function renderUI() {
  hits = [];
  ctx.clearRect(0, 0, CW, CH); ctx.textBaseline = 'top';
  if (screen) { drawScreen(); return; }
  if (wave) drawWave();
  // weather
  if (sc().outdoor && (G.raining || G.snowing)) {
    if (particles.length !== 80 || particles.snow !== G.snowing) { particles = Array.from({ length: 80 }, () => ({ x: Math.random() * CW, y: Math.random() * CH, s: Math.random() })); particles.snow = G.snowing; }
    for (const p of particles) {
      const sh = 1 - NIGHT_DIM * 0.85, cs = (r, g, b, al) => `rgba(${Math.round(r * sh)},${Math.round(g * sh)},${Math.round(b * (0.15 + 0.85 * sh))},${al})`;
      if (G.snowing) { p.y += 0.8 + p.s; p.x += Math.sin(performance.now() / 600 + p.s * 9) * 0.6; ctx.fillStyle = cs(255, 255, 255, 0.85); ctx.fillRect(p.x, p.y, p.s > 0.7 ? 6 : 4, p.s > 0.7 ? 6 : 4); }
      else { p.y += 12 + p.s * 4; p.x -= 1.5; ctx.fillStyle = cs(190, 215, 255, 0.55); ctx.fillRect(p.x, p.y, 2, 16); }
      if (p.y > CH) { p.y = -20; p.x = Math.random() * CW; }
    }
  }
  if (G.scene === 'haggle') {
    box(274, 470, 600, 120);
    if (!haggle.done) {
      drawRich('Press [#ffd84a]Space[/] at the right time!', CW / 2, 488, 22, 560, 'center');
      ctx.fillStyle = '#3a2a1e'; ctx.fillRect(314, 530, 520, 24); ctx.fillStyle = '#5f9a42'; ctx.fillRect(314 + 520 * 0.4, 530, 520 * 0.2, 24);
      ctx.fillStyle = '#ffd84a'; ctx.fillRect(314 + 520 * 0.5 - 520 * 0.035, 530, 520 * 0.07, 24);
      ctx.fillStyle = '#ffffff'; ctx.fillRect(314 + 520 * haggle.v - 4, 522, 8, 40);
    } else drawRich(haggle.text, CW / 2, 500, 24, 560, 'center');
  }
  // status (top left)
  const s = S(); const time = `${String(G.hour % 24).padStart(2, '0')}:${String(Math.floor(G.minute)).padStart(2, '0')}`;
  box(12, 10, 300, 74, 'rgba(20,14,11,0.78)', '#6a4f36');
  drawRich(`[${SEASON_COLOR[s.season]}]${SEASONS[s.season]}[/] Day ${G.day}  ${time}`, 26, 20, 22, 290);
  { const st = guideStep(); if (st >= 0 && st < 3) {                       // first-day guide card
    // stack from the top so a wrapped task line never runs into the hint (the card grows to fit)
    const tl = richLines(GUIDE[st][0], 18, 450, '#f6efe2').length, hl = richLines(GUIDE[st][1], 13, 450, '#c8c0b0').length;
    const taskY = 118, hintY = taskY + Math.round(tl * 18 * 1.3) + 4, cardH = hintY - 90 + Math.round(hl * 13 * 1.3) + 10;
    box(12, 90, 470, cardH, 'rgba(20,14,11,0.86)', '#c89552');
    drawRich(`[#ffd84a]Today[/]  [#c8c0b0]${st + 1}/3[/]`, 24, 98, 15, 440);
    drawRich(GUIDE[st][0], 24, taskY, 18, 450);
    drawRich(GUIDE[st][1], 24, hintY, 13, 450, 'left', '#c8c0b0');
  } }
  drawRich(`${G.snowing ? '[#e4ecf4]Snow[/]' : G.raining ? '[#8fb8ff]Rain[/]' : '[#ffe28a]Sunny[/]'}   [#ffd84a]${G.gold}G[/]   [#ff8fb1]Heart ${Math.round(G.heart)}[/]`, 26, 50, 18, 290);
  // bars (top right)
  const bars = [['HP', G.health, '#e0483e'], ['Food', G.hunger, '#e0a13a'], ['Water', G.thirst, '#58a4e4'], ['Energy', G.energy, '#7fd36a']];
  box(CW - 262, 10, 250, 112, 'rgba(20,14,11,0.78)', '#6a4f36');
  bars.forEach(([n, v, col], i) => {
    const y = 22 + i * 24; drawRich(n, CW - 248, y, 15, 70, 'left', '#d8ccbc');
    ctx.fillStyle = '#2a201a'; ctx.fillRect(CW - 178, y + 2, 152, 14); ctx.fillStyle = col; ctx.fillRect(CW - 178, y + 2, 152 * Math.max(0, Math.min(1, v / 100)), 14);
    if (n === 'Energy') { ctx.fillStyle = 'rgba(0,0,0,0.5)'; const cap = maxEnergy() / 100; ctx.fillRect(CW - 178 + 152 * cap, y + 2, 152 * (1 - cap), 14); }
  });
  // toasts
  toasts.forEach((t, i) => {
    ctx.globalAlpha = Math.min(1, t.t / 0.5); const y = 96 + i * 42 + (broadcast && !announce && !dialogue && !panel && (G.scene === 'farm' || G.scene === 'market') ? 40 : 0);
    ctx.fillStyle = 'rgba(12,9,7,0.72)'; ctx.fillRect(CW / 2 - 400, y, 800, 36); drawRich(t.text, CW / 2, y + 8, 18, 780, 'center'); ctx.globalAlpha = 1;
  });
  // hotbar
  if (G.scene !== 'haggle' && !dialogue) {
    const items = hotbarItems(); const sel = selectedItem(); const si = items.indexOf(sel);
    if (si >= 0 && (si < hotOffset || si >= hotOffset + 8)) hotOffset = Math.max(0, si - 7);
    hotOffset = Math.max(0, Math.min(hotOffset, Math.max(0, items.length - 8)));
    const x0 = CW / 2 - (8 * 66) / 2;
    for (let i = 0; i < 8; i++) {
      const n = items[hotOffset + i]; const x = x0 + i * 66, y = CH - 76;
      box(x, y, 60, 60, 'rgba(32,24,18,0.9)', n && n === sel ? '#ffd84a' : '#6a4f36');
      if (n) { const im = IMG[iconKey(n)]; if (im) ctx.drawImage(im, x + 6, y + 6, 48, 48);
        const d = ITEMS[n]; const label = d.tool === 'can' ? String(G.water) : d.cat === 'Tool' ? '' : String(G.inv[n]);
        if (label) drawRich(label, x + 54, y + 38, 15, 50, 'right'); hit(x, y, 60, 60, () => selectIndex(hotOffset + i)); }
      drawRich(String(i + 1), x + 6, y + 4, 12, 20, 'left', '#a89888');
    }
    if (sel) drawRich(sel, CW / 2, CH - 104, 18, 400, 'center', '#f6efe2');
    if (items.length > 8) drawRich(`${hotOffset + 1}-${Math.min(items.length, hotOffset + 8)} / ${items.length}  (wheel)`, x0 + 8 * 66 + 8, CH - 56, 14, 200, 'left', '#a89888');
  }
  // contextual prompt
  const prompt = promptText(); if (prompt && !dialogue && !panel) { ctx.fillStyle = 'rgba(12,9,7,0.7)'; ctx.fillRect(CW / 2 - 250, CH - 140, 500, 30); drawRich(prompt, CW / 2, CH - 134, 16, 480, 'center', '#ffe9b0'); }
  drawBroadcast();
  drawPanel();
  // dialogue
  if (dialogue) {
    box(124, CH - 216, 900, 200, 'rgba(26,18,14,0.95)', '#a8784a');
    let tx = 160; const im = dialogue.portrait ? IMG[dialogue.portrait] : null;
    if (im) { const k = Math.floor(150 / im.height); ctx.drawImage(im, 150, CH - 200, im.width * k, im.height * k); tx = 150 + im.width * k + 24; }
    drawRich(`[#ffd84a]${dialogue.name}[/]`, tx, CH - 198, 22, 1000 - tx);
    drawRich(dialogue.lines[dialogue.i], tx, CH - 166, 19, 1004 - tx);
    drawRich(dialogue.choice ? `[Y] ${dialogue.choice.yl}     [N] ${dialogue.choice.nl}` : (dialogue.i < dialogue.lines.length - 1 ? '[E] Next' : '[E] Close'), 1004, CH - 52, 16, 400, 'right', '#d8ccbc');
  }
  // announcement
  if (announce) {
    ctx.globalAlpha = Math.min(1, announce.t / 0.6);
    const lines = richLines(announce.text, 20, 700, '#f6efe2'); const h = Math.min(520, lines.length * 26 + 50);
    box(CW / 2 - 380, CH / 2 - h / 2 - 30, 760, h, 'rgba(14,12,20,0.93)', '#8a6aa8');
    drawRich(announce.text, CW / 2, CH / 2 - h / 2 - 6, 20, 700, 'center');
    if (announce.t < 9000) drawRich('[Space] Close', CW / 2 + 360, CH / 2 + h / 2 - 54, 14, 200, 'right', '#a89888');
    ctx.globalAlpha = 1;
  }
}
function promptText() {
  { const su = summerSpot() || autumnSpot() || folkSpot(); if (su) return su[0]; }   // F-2a
  if (G.scene === 'farm') {
    { const rp = ritePrompt(); if (rp && !VILLAGERS.some(v => vIn(v) && near(...vPos(v), 1.0))) return rp;
      const v = VILLAGERS.find(v => vIn(v) && near(...vPos(v), 1.0)); if (v) return sittingOut(v) && S().masilDay !== G.day ? `[E] Sit with ${v.name} (masil)` : `[E] Talk to ${v.name}`;
      const ch = choreNear(); if (ch) { const w = VILLAGERS.find(x => x.id === ch.who), c = vNext(w); return c?.kind === 'Pumasi' && c.spot === ch.id && villagerProgress(w.id).invited && vReady(w) ? `[E] Help out (${villagerProgress(w.id).chore}/${c.steps.length})` : ({ steamer: 'Rice-cake steamer', forge: 'Forge and bellows', briquettes: 'Coal briquettes', sled: 'Ice sled', freezer: 'Old freezer', weeds: 'The old school road', postbike: 'Red motorbike' })[ch.id]; } }
    if (isSpring()) {   // F-1
      if (monaegiNow() && near(PLANT_AT[0], PLANT_AT[1], 1.3)) return `[E] Plant a bunch of seedlings (${Sp().planted}/${SPR.plantSteps})`;
      if (!Sp().monaegiDone && springDay() >= SPR.notice && near(SEEDBED[0], SEEDBED[1] + 0.35, 1.3)) return Sp().seedSown < 0 ? '[E] Sow rice seed in the seedbed' : seedStage() < 3 ? '[E] Water the seedbed' : 'The seedlings are ready';
      if (near(SLUICE[0], SLUICE[1] + 0.35, 1.3)) return !Sp().watered && springDay() >= SPR.waterFrom ? `[E] Let water into the paddy (${Sp().waterSteps}/${SPR.waterSteps})` : 'The sluice';
    }
    if (near(3.68, -0.4, 1.2)) return '[E] Drink and refill your watering can';
    if (starVineOpen() && near(LADDER[0], LADDER[1] - 1.0, 1.2)) return '[E] Climb the glowing vine';
    if (near(POND[0], POND[1], 1.9)) return fishing ? (fishing.state === 'bite' ? '[#ffd84a][E] NOW![/]' : 'Waiting for a bite...') : (has('Fishing Rod') ? '[E] Fish' : 'The stream is full of fish');
    if (near(DOOR[0], DOOR[1], 1.6)) return 'Home';
    const jp = jangPrompt(); if (jp) return jp;
    if (near(COMPOST[0], COMPOST[1], 1.4)) return G.compostReady ? `[E] Take ${G.compostReady} bag(s) of compost` : ORGANIC.has(selectedItem()) ? `[E] Put ${selectedItem()} in the heap  (Shift+E: all)` : `Compost heap (${G.compostPoints} inside)`;
    if (G.px < MAPB.x0 + 2.2 && Math.abs(G.py + 9.1) < 1.4) return F().open ? '← To the forest' : 'Gray thorns block the forest path';
    if (G.px > MAPB.x1 - 2.4 && Math.abs(G.py + 10.6) < 1.4) return Lk().open ? 'To the lake →' : 'Tall gray reeds block the path to the lake';
    if (G.px > MAPB.x1 - 2.2 && Math.abs(G.py + 4.5) < 1.3) return 'To the market →';
    if (debrisAt(Math.floor(G.px), Math.floor(G.py - 0.4)) === 'g' || ['k', 'o'].some(ch => [[1, 0], [-1, 0], [0, 1], [0, -1]].some(([dx, dy]) => debrisAt(Math.floor(G.px) + dx, Math.floor(G.py - 0.4) + dy) === ch))) {
      const it = ITEMS[selectedItem()] || {}; return it.tool === 'hoe' || it.tool === 'scythe' ? 'Click to clear the old field' : 'The old field: clear it with a hoe or scythe';
    }
  } else if (G.scene === 'home') { const h = homeSpot(); if (h) return h[0]; if (onBedding()) return '[E] Lie down on the bedding and end the day'; if (G.py < -1.0 && G.px > 2.1 && G.px < 3.4) return 'Out to the porch';
  } else if (G.scene === 'market') {
    { const rp = ritePrompt(); if (rp && !VILLAGERS.some(v => vIn(v) && near(...vPos(v), 1.0))) return rp;
      const v = VILLAGERS.find(v => vIn(v) && near(...vPos(v), 1.0)); if (v) return sittingOut(v) && S().masilDay !== G.day ? `[E] Sit with ${v.name} (masil)` : `[E] Talk to ${v.name}`;
      const ch = choreNear(); if (ch) { const w = VILLAGERS.find(x => x.id === ch.who), c = vNext(w); return c?.kind === 'Pumasi' && c.spot === ch.id && villagerProgress(w.id).invited && vReady(w) ? `[E] Help out (${villagerProgress(w.id).chore}/${c.steps.length})` : ({ steamer: 'Rice-cake steamer', forge: 'Forge and bellows', briquettes: 'Coal briquettes', sled: 'Ice sled', freezer: 'Old freezer', weeds: 'The old school road', postbike: 'Red motorbike' })[ch.id]; } }
    if (near(-4.2, -2.0, 1.1)) return '[E] Share the food you hold (Shift+E: more)';
    if (!roomAt(G.px, G.py) && near(TAP[0], TAP[1] + 0.3, 1.15)) return '[E] Drink at the village tap and fill your can';   // W-1
    if (isMarketDay(G.day) && near(HAGGLER[0], HAGGLER[1], 1.3)) return G.market.haggled ? 'The old farmer is done haggling for today' : '[E] Haggle with the old farmer';
    if (near(STORE_KEEPER[0], STORE_KEEPER[1] - 0.9, 1.4)) return '[E] Buy and sell';
    { const r = !roomAt(G.px, G.py) && ROOMS.find(r => near(r.entranceX, r.entranceY, 1.0)); if (r) return `[E] Go into ${r.nameEn}`; }
    { const r = roomAt(G.px, G.py); if (r) { const d0 = roomW(r, r.doorX0, 0)[0], d1 = roomW(r, r.doorX1, 0)[0], front = roomW(r, 0, r.h - r.frontH)[1]; if (G.px > d0 - 0.4 && G.px < d1 + 0.4 && G.py < front + 1.0) return 'Out to the lane'; } }
    { const vs = vSpotNear(); if (vs) return villageHint(vs); }   // V-1
    if (G.px < -7 && Math.abs(G.py) < 2) return 'Back to the farm';
  } else if (G.scene === 'sunset') {
    if (near(HRACK[0], HRACK[1], 1.5)) { const h = Hl(); return h.drying.some(d => G.day >= d) ? '[E] Take down the dried persimmons' : has('Persimmon') ? '[E] Hang your persimmons' : h.drying.length ? 'The persimmons are drying' : 'A drying rack for persimmons'; }
    if (near(HBENCH[0], HBENCH[1], 1.6)) return '[E] Sit in the pavilion and look out over the valley';
    const i = HTREES.findIndex(([x, y]) => near(x + 0.5, y + 0.5, 1.6));
    if (i >= 0) { const t = Hl().tree[i], k = HTREES[i][2]; return t === 0 ? `An old ${KIND[k]} tree: prune it (Scythe)` : t === 1 ? `Give it Earth's Breath` : hasFruit(i) ? `Click to pick ${FRUIT[k]}` : `${KIND[k] === 'apple' ? 'An' : 'A'} ${KIND[k]} tree, growing fruit`; }
    if (G.py < HILB.y0 + 2) return 'Back to the farm ↓';
  } else if (G.scene === 'lake') {
    { const v = VILLAGERS.find(v => vIn(v) && near(...vPos(v), 1.0)); if (v) return sittingOut(v) && S().masilDay !== G.day ? `[E] Sit with ${v.name} (masil)` : `[E] Talk to ${v.name}`;   // F-2b
      const ch = choreNear(); if (ch) { const w = VILLAGERS.find(x => x.id === ch.who); return canChoreAt(w, ch.id) ? `[E] Help out (${villagerProgress(w.id).chore}/${vNext(w).steps.length})` : 'Sluice wheel'; } }
    if (LFISH.some(([x, y]) => near(x, y, 1.3))) return fishing ? (fishing.state === 'bite' ? '[#ffd84a][E] NOW![/]' : 'Waiting for a bite...') : (has('Fishing Rod') ? '[E] Fish' : 'You need a fishing rod to fish here');
    if (near(LSTEPS[0], LSTEPS[1], 1.3)) return '[E] Let your fish go into the lake';
    if (near(LBENCH[0], LBENCH[1], 1.3)) return Lk().restDay === G.day ? 'The willow sways' : '[E] Rest under the willow';
    if (G.px < LAKB.x0 + 2) return '← Back to the farm';
  } else if (G.scene === 'forest') {
    if (samjitNow() && near(FSEAT[0], FSEAT[1], 1.6)) return '[E] Join the flower-pancake picnic (Samjitnal)';
    if (near(FSEAT[0], FSEAT[1], 1.3)) return F().restDay === G.day ? '[E] Drink from the spring' : '[E] Rest by the spring';
    if (near(FTREE[0], FTREE[1] + 0.6, 2.2)) return '[E] Look at the old zelkova';
    const i = FSPOTS.findIndex(([x, y]) => near(x + 0.5, y + 0.5, 1.6));
    if (i >= 0) { const st = F().sapling[i]; return st < 0 ? (has('Acorn') ? 'Click the pebble ring with the Acorn to plant it' : 'An empty spot. Acorns turn up on the forest floor.') : st >= 3 ? 'This clearing is full of color' : F().watered[i] ? `Sapling ${st}/3: watered today` : `Sapling ${st}/3: water it today`; }
    if (G.px > FORB.x1 - 2) return 'Back to the farm →';
  } else if (G.scene === 'hill') { if (near(0, -4.4, 1.4)) return '[E] Climb back down'; if (near(5.1, -2.0, 1.5)) return '[E] Sit and watch the stars'; }
  return '';
}

// ------------------------------------------------------------------ save
const SAVE_KEY = 'mlf-preview-v2';
function save() { try { localStorage.setItem(SAVE_KEY, JSON.stringify(G)); } catch (e) { /* storage unavailable: preview still works */ } }
function load() { try { const s = localStorage.getItem(SAVE_KEY); if (s) { G = JSON.parse(s); migrateNames(); autumnBegin(G.day); return true; } } catch (e) { /* ignore */ } return false; }
function migrateNames() {   // old saves: Bread -> Rice Cake and so on (same rule as ItemDB.Normalize)
  for (const [o, n] of Object.entries(ALIASES)) if (G.inv[o]) { G.inv[n] = (G.inv[n] || 0) + G.inv[o]; delete G.inv[o]; }
  if (ALIASES[G.selected]) G.selected = ALIASES[G.selected];
}

// ------------------------------------------------------------------ input
uiCanvas.addEventListener('keydown', e => {
  if (['Space', 'ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight', 'Tab'].includes(e.code)) e.preventDefault();
  if (!keys[e.code]) pressed[e.code] = true; keys[e.code] = true;
});
uiCanvas.addEventListener('keyup', e => { keys[e.code] = false; });
uiCanvas.addEventListener('blur', () => { for (const k in keys) keys[k] = false; });
function canvasPoint(e) { const r = uiCanvas.getBoundingClientRect(); return [(e.clientX - r.left) * CW / r.width, (e.clientY - r.top) * CH / r.height]; }
uiCanvas.addEventListener('mousedown', e => {
  uiCanvas.focus(); const [x, y] = canvasPoint(e);
  if (dialogue) return;
  for (let i = hits.length - 1; i >= 0; i--) { const h = hits[i]; if (x >= h.x && x <= h.x + h.w && y >= h.y && y <= h.y + h.h) { h.fn(); return; } }
  if (G.dead || G.scene === 'haggle') return;
  if (e.button === 2) { eat(selectedItem()); return; }
  const [wx, wy] = toWorld(x, y); worldClick(wx, wy);
});
uiCanvas.addEventListener('contextmenu', e => e.preventDefault());
uiCanvas.addEventListener('wheel', e => { e.preventDefault(); const it = hotbarItems(); const i = it.indexOf(selectedItem()); selectIndex(i + (e.deltaY > 0 ? 1 : -1)); }, { passive: false });

// preview tools
const $ = id => document.getElementById(id);
$('t-heart').onclick = () => { changeHeart(10, 'Preview tool'); uiCanvas.focus(); };
$('t-day').onclick = () => { if (!G.dead) { endDay(false); if (G.scene === 'haggle') go('farm', ...arrival('MiniGame')); } uiCanvas.focus(); };
$('t-items').onclick = () => {
  [['Carrot', 5], ['Strawberry', 4], ['Corn', 3], ['Apple', 4], ['Minnow', 2], ['Carp', 1], ['Sunshine Shard', 2], ["Earth's Breath", 2], ['Star Fragment', 3], ['Wood', 12], ['Stone', 16], ['Campfire', 1], ['Rice Cake', 2], ['Potato Seed', 4], ['Strawberry Seed', 4], ['Corn Seed', 4]].forEach(([n, c]) => add(n, c));
  toast('Preview: items added to your bag.'); uiCanvas.focus();
};
$('t-market').onclick = () => {   // skip ahead to the next market day and walk into the market
  if (G.dead) return;
  let guard = 0; while (!isMarketDay(G.day) && guard++ < 6) endDay(false);
  announce = null; go('market', -7.6, -3.6); uiCanvas.focus();
};
$('t-hill').onclick = () => { S().kindness = Math.max(S().kindness, 60); unlock('starhill'); G.raining = G.snowing = false; if (G.hour < 20) { G.hour = 20; G.minute = 30; } toast('Preview: Star Hill is open. The vine glows at the meadow edge at night.'); uiCanvas.focus(); };
$('t-forest').onclick = () => {
  if (G.heart < 30) changeHeart(30 - G.heart, 'Preview tool');
  if (S().season < 1) { S().season = 1; S().highest = Math.max(S().highest, 1); G.story.seasonStart = G.day; }
  forestCheckOpen(); add('Acorn', 3); if (!has('Mattock')) add('Mattock');
  toast('Preview: spring, the forest is open. +3 Acorn, Mattock. The flower arch is at the west end of the farm lane.', 5); uiCanvas.focus();
};
$('t-hill2').onclick = () => {
  if (G.heart < 85) changeHeart(85 - G.heart, 'Preview tool');
  if (S().season < 3) { S().season = 3; S().highest = 3; unlock('season_autumn'); G.story.seasonStart = G.day; }
  forestCheckOpen(); lakeCheckOpen(); hillCheckOpen(); add("Earth's Breath", 6); add('Persimmon', 4);
  toast('Preview: autumn, Sunset Hill is open (south lane of the farm). +6 Earth\'s Breath, 4 Persimmons.', 5); uiCanvas.focus();
};
$('t-ending').onclick = () => {   // F-4a: the letter at home; press again (after looking at all five) for the housewarming evening
  if (G.dead) return; screen = null; panel = null; dialogue = null; announce = null;
  if (S().season !== 3) $('t-autumn').onclick();
  if (En().partyDay >= 0 && !En().partyDone) { while (G.day < En().partyDay) endDay(false); announce = null; dialogue = null; G.hour = 17; G.minute = 30; go('home', 2.4, -1.4); uiCanvas.focus(); return; }
  VILLAGERS.forEach(v => { const p = villagerProgress(v.id); p.met = true; p.wish = v.chapters.length; });
  Object.assign(Au(), { gimjangDone: true, riceDone: true, saltDone: true }); G.heart = Math.max(G.heart, 95);
  go('home', 2.4, -1.4); uiCanvas.focus();
};
$('t-winter2').onclick = () => {   // F-4b: the second winter; press again for the next day something happens
  if (G.dead) return; screen = null; panel = null; dialogue = null;
  if (!w2On()) {
    if (S().season !== 3) $('t-autumn').onclick();
    VILLAGERS.forEach(v => { const p = villagerProgress(v.id); p.met = true; p.wish = v.chapters.length; });
    Object.assign(Au(), { gimjangDone: true, riceDone: true, saltDone: true }); Rt().boreumDone = true; Object.assign(En(), { reply: En().reply || 'stay', kept: [...THINGS], partyDay: G.day, partyDone: true });
    if (!Rt().wish) Rt().wish = 'sleep'; if (!Su().dyeWish) { Su().dyeWish = 'someone'; Su().dyeDay = Math.max(1, G.day - 30); }
    unlock('ending_seen'); G.heart = Math.max(G.heart, 95); while (!w2On()) endDay(false); G.hour = 9;
  } else {
    const next = [3, 5, 8, 10].find(n => n > w2Day()); if (!next) { toast('Preview: that was the last rite so far. Spring comes next.', 4); uiCanvas.focus(); return; }
    while (w2Day() < next) endDay(false); G.hour = { 3: 9, 5: 16, 8: 10, 10: 19 }[next];
  }
  announce = null; dialogue = null; panel = null; G.minute = 0; G.energy = maxEnergy(); G.hunger = Math.max(G.hunger, 70); G.thirst = Math.max(G.thirst, 70);
  const d = w2Day(); if (d >= 8 && (G.inv.Wood || 0) < 5) add('Wood', 5); if (d >= 10) W2().wood = woodNeed();
  const at = d === 1 ? [SNOW_AT[0] + 1.1, SNOW_AT[1] - 0.2] : d <= 5 ? [YPOT[0], YPOT[1] - 0.6] : [DALJIP[0], DALJIP[1] - 1.1];
  go('farm', at[0], at[1]); uiCanvas.focus();
};
$('t-summer').onclick = () => {   // F-2a: jump to the next summer rite and stand beside it
  if (G.dead) return;
  if (S().season !== 2) { S().season = 2; S().highest = Math.max(S().highest, 2); G.story.seasonStart = G.day; G.story.summer = null; G.heart = Math.max(G.heart, THRESH[2]);
    VILLAGERS.forEach(v => { const p = villagerProgress(v.id); p.met = !v.arrives; p.wish = Math.max(p.wish, v.chapters.filter(c => (c.sn || 0) < 2).length); }); }   // F-2b: summer stories open from here
  forestCheckOpen(); lakeCheckOpen(); screen = null; panel = null;
  const next = [3, 5, 8, 13, 14, 15, 18].find(d => d > sumDay()) || 0;
  if (!next) { toast('Preview: that was the last summer rite. Go to bed: autumn comes in the morning.', 4); uiCanvas.focus(); return; }
  while (sumDay() < next) endDay(false);
  announce = null; dialogue = null; G.minute = 0; G.hunger = Math.max(G.hunger, 60); G.thirst = Math.max(G.thirst, 60);
  const [sc, x, y, h] = { 3: ['lake', 258.4, -0.9, 10], 5: ['market', 11.5, -7.6, 11], 8: ['market', POT_AT[0] + 0.2, POT_AT[1] - 0.5, 13], 13: ['farm', PLANT_AT[0], PLANT_AT[1], 9], 14: ['farm', BALSAM[0], BALSAM[1] + 0.8, 10], 15: ['farm', DYE_AT[0] + 0.4, DYE_AT[1] + 0.5, 18], 18: ['market', CREEK_AT[0], CREEK_AT[1], 13] }[next];
  go(sc, x, y); G.hour = h; uiCanvas.focus();
};
$('t-autumn').onclick = () => {   // F-3a: jump to the next autumn rite and stand beside it
  if (G.dead) return;
  if (S().season !== 3) { S().season = 3; S().highest = 3; unlock('season_autumn'); G.story.autumn = null; autumnBegin(G.day); G.heart = Math.max(G.heart, THRESH[3]);
    VILLAGERS.forEach(v => { const p = villagerProgress(v.id); p.met = true; p.wish = Math.max(p.wish, v.chapters.filter(c => (c.sn || 0) < 3).length); }); hillCheckOpen(); add('Red Pepper', 6); add('Napa Cabbage', 2); }   // F-3b: autumn stories open from here
  forestCheckOpen(); lakeCheckOpen(); screen = null; panel = null;
  const d = sumDay(); let next = [4, 6, 7, 10, 12, 13, 19, 20].find(n => n > d) || 0, eve = false;
  if (d === AUT.chuseok && !Au().moonDone && G.hour < 18) { next = d; eve = true; }
  if (!next) { toast("Preview: that was the year's last rite.", 4); uiCanvas.focus(); return; }
  while (sumDay() < next) endDay(false);
  announce = null; dialogue = null; G.minute = 0; G.hunger = Math.max(G.hunger, 60); G.thirst = Math.max(G.thirst, 60);
  const [sc, x, y, h] = eve ? ['market', TREE_AT[0] + 0.2, TREE_AT[1] - 0.6, 18] : { 4: ['forest', GRAVE[0] + 0.4, GRAVE[1] - 1.3, 10], 6: ['market', POT_AT[0] + 0.2, POT_AT[1] - 0.5, 17], 7: ['market', HOUSEA[0] - 0.7, HOUSEA[1] - 0.5, 14],
    10: ['market', MATS[0], MATS[1] - 0.6, 13], 13: ['market', CHORES[0].x + 0.1, CHORES[0].y - 0.5, 10], 12: ['farm', PLANT_AT[0], PLANT_AT[1], 9], 19: ['farm', GIMJANG[0], GIMJANG[1] - 0.5, 10], 20: ['farm', GIMJANG[0], GIMJANG[1] - 0.5, 10] }[next];
  go(sc, x, y); G.hour = h; uiCanvas.focus();
};
$('t-folk').onclick = () => {   // F-3b: the next autumn story, whoever's opens first
  if (G.dead) return;
  if (S().season !== 3) $('t-autumn').onclick();
  announce = null; dialogue = null; panel = null; screen = null;
  const opens = v => { const c = vNext(v); return c ? Math.max(villagerProgress(v.id).lastDay + 2, c.sn === 3 ? (G.story.seasonStart || 1) + (c.from || 1) - 1 : 0, G.day) : 1e9; };
  const v = VILLAGERS.slice().sort((a, b) => opens(a) - opens(b))[0]; if (!vNext(v)) { toast("Preview: that was everyone's last story.", 4); uiCanvas.focus(); return; }
  while (G.day < opens(v) || riteOn(G.day)) endDay(false);
  announce = null; dialogue = null; G.minute = 0; G.hunger = Math.max(G.hunger, 60); G.thirst = Math.max(G.thirst, 60); G.energy = maxEnergy();
  const c = vNext(v), s = CHORES.find(s => s.id === c.spot);
  if (c.kind === 'Pumasi') { go(s.scene, s.x + 0.3, s.y - 0.5); G.hour = 10; if (!roomAt(s.x, s.y)) v.atSpot = MEET_THERE.includes(s.id); say(v.name, invite(v, c), villagerSprite(v)); }
  else { const eve = c.kind === 'Masil'; G.hour = eve ? 18 : 11; const sc = eve && v.es ? v.es : v.scene; go(sc, 0, 0); v.atSpot = false; const [x, y] = vPos(v); G.px = x + (eve ? 0.3 : 0); G.py = y - 0.75; if (!eve) { add('Rice Cake', 1); G.selected = 'Rice Cake'; } }
  uiCanvas.focus();
};
$('t-lake').onclick = () => {
  if (G.heart < 60) changeHeart(60 - G.heart, 'Preview tool');
  if (S().season < 2) { S().season = 2; S().highest = Math.max(S().highest, 2); G.story.seasonStart = G.day; }
  forestCheckOpen(); lakeCheckOpen(); if (!has('Fishing Rod')) add('Fishing Rod'); add('Minnow', 4); add('Carp', 3);
  toast('Preview: summer, the lake is open. +Fishing Rod, 4 Minnow, 3 Carp. The lake path is at the south-east of the farm.', 5); uiCanvas.focus();
};
// the sound board (listen to every sound and piece of music)
{ const sb = $('soundboard'); if (sb) {
  const btn = (label, fn) => { const b = document.createElement('button'); b.type = 'button'; b.textContent = label; b.onclick = () => { sndInit(); fn(b); }; sb.appendChild(b); return b; };
  btn('소리 끄기', b => { SND.on = !SND.on; b.textContent = SND.on ? '소리 끄기' : '소리 켜기'; b.classList.toggle('on', !SND.on); uiCanvas.focus(); });
  const tracks = [['타이틀', 'title'], ['농장 (마음 따라 3겹)', 'farm'], ['장터 (장날 장구)', 'market'], ['대보름 풍물', 'boreum'], ['봄 (데모 끝)', 'spring']];
  for (const [label, id] of tracks) btn('♪ ' + label, b => { SND.test = SND.test === id ? null : id; document.querySelectorAll('#soundboard button.on').forEach(x => { if (x !== b && x.textContent.startsWith('♪')) x.classList.remove('on'); }); b.classList.toggle('on', SND.test === id); });
  const fxs = $('sfxboard');
  if (fxs) for (const k of Object.keys(AUDIO).filter(k => !k.startsWith('mus_') && !k.startsWith('amb_') && k !== 'step')) { const b = document.createElement('button'); b.type = 'button'; b.textContent = k; b.onclick = () => { sndInit(); sfx(k, 1, 0); }; fxs.appendChild(b); }
} }
$('t-night').onclick = () => { G.hour = Math.max(G.hour, 20); G.minute = 30; toast('Preview: it is night now.'); uiCanvas.focus(); };
$('t-speed').onclick = e => { speed = speed === 1 ? 4 : 1; e.currentTarget.classList.toggle('on', speed === 4); e.currentTarget.textContent = speed === 4 ? '시간 1배속' : '시간 4배속'; uiCanvas.focus(); };
$('t-new').onclick = () => { newGame(); toasts = []; dialogue = null; panel = null; announce = null; G.spirit = null; save(); startOpening(); uiCanvas.focus(); };

function introAnnounce() {
  showAnnounce('[#ff8fb1]A new life begins[/]\n\n"Day after day in the gray city felt endless. So I left it all behind and set out for a quiet village. I wonder... can I build my happiness again?"\n\nThe world is gray. It is winter in your heart.\nEat, drink, rest and go to bed on time: spring will come.\n\n[#c8c0b0]Till the dirt (Hoe) → plant (Carrot Seed) → water → sleep. Walk into trees and rocks to gather.\nEast of the yard, the vegetable plots wait. Only one is soft enough to farm; the others have gone gray and hard. A compost heap can bring them back.[/]', 14);
}

// ------------------------------------------------------------------ title screen + opening + first-day guide (D-1)
let screen = null;   // { kind: 'title', sel, confirm } | { kind: 'opening', i, shown, fade }
const OPENING = [
  ['bg_city', 'Overtime, then more overtime. One day the whole world started to look gray.'],
  ['op_bus', 'I quit, packed one suitcase, and took the last bus out to the countryside.'],
  ['op_arrive', 'An old house no one had lived in for years. Gray, just like me.'],
  ['op_arrive_color', 'I decided to take care of it, and of myself, a little at a time.'],
];
function titleItems() {
  if (screen.confirm) return [['Cancel', () => { screen.confirm = false; screen.sel = 0; }], ['Start over', () => { newGame(); toasts = []; dialogue = null; panel = null; announce = null; G.spirit = null; save(); startOpening(); }]];
  const list = [];
  if (resumed) list.push([`Continue  [#c8c0b0]${SEASONS[G.story.season]}, day ${G.day}[/]`, () => { screen = null; toast(`Welcome back. Day ${G.day}.`); }]);
  list.push(resumed ? ['New Game', () => { screen.confirm = true; screen.sel = 0; }] : ['Start', () => startOpening()]);
  return list;
}
function startOpening() { screen = { kind: 'opening', i: 0, shown: 0, fade: 0.4 }; }
function updateScreen(dt) {
  if (screen.kind === 'title') {
    const items = titleItems();
    if (pressed.ArrowUp || pressed.KeyW) screen.sel = (screen.sel + items.length - 1) % items.length;
    if (pressed.ArrowDown || pressed.KeyS) screen.sel = (screen.sel + 1) % items.length;
    if (pressed.Enter || pressed.Space || pressed.KeyE) items[screen.sel][1]();
    else if (screen.confirm && pressed.Escape) { screen.confirm = false; screen.sel = 0; }
  } else {
    const line = OPENING[screen.i][1];
    if (screen.fade > 0) screen.fade -= dt; else screen.shown += dt;
    if (pressed.Escape) { screen = null; return; }
    if (pressed.Enter || pressed.Space || pressed.KeyE) {
      if (screen.shown * 28 < line.length) screen.shown = line.length / 28 + 0.01;
      else if (++screen.i >= OPENING.length) screen = null; else { screen.shown = 0; screen.fade = 0.4; }
    }
  }
}
function drawScreen() {
  ctx.fillStyle = '#000'; ctx.fillRect(0, 0, CW, CH); ctx.imageSmoothingEnabled = false;
  hit(0, 0, CW, CH, () => {});
  if (screen.kind === 'title') {
    const bg = IMG['World/title_bg']; if (bg) ctx.drawImage(bg, 0, 0, CW, CH);
    const kx = CW / 384, ky = CH / 216, fire = IMG['World/title_fire'], logo = IMG['World/title_logo_en'];      // same places as TitleScreen.cs
    if (fire) ctx.drawImage(fire, 120 * (Math.floor(performance.now() / 111) % 8), 0, 120, 164, 208 * kx, 16 * ky, 120 * kx, 164 * ky);
    if (logo) ctx.drawImage(logo, 22 * kx, 22 * ky, logo.width * kx, logo.height * ky);
    drawRich('A tired heart, a quiet village, and color slowly coming back.', 68, 262, 17, 640);
    if (screen.confirm) drawRich('[#ffd84a]Start over? Your current save will be erased.[/]', 68, 300, 18, 640);
    titleItems().forEach(([text, act], i) => {
      const w = 312, h = 40, x = 68, y = 340 + i * 50, on = i === screen.sel;
      box(x, y, w, h, 'rgba(20,14,11,0.96)', on ? '#ffd84a' : '#c89552');
      drawRich(on ? `[#ffd84a]${text.replace(/\[#c8c0b0\]|\[\/\]/g, '')}[/]` : text, x + w / 2, y + 10, 20, 300, 'center');
      hit(x, y, w, h, () => { screen.sel = i; act(); });
    });
    drawRich('Up/Down choose   Enter select   (mouse works too)', 68, CH - 26, 13, 640, 'left', '#c8c0b0');
  } else {
    const [key, line] = OPENING[screen.i], im = IMG['World/' + key];
    ctx.fillStyle = '#c89552'; ctx.fillRect(CW / 2 - 434, 20, 868, 494);
    if (im) ctx.drawImage(im, CW / 2 - 430, 24, 860, 486);
    box(CW / 2 - 434, 530, 868, 70, 'rgba(20,14,11,0.96)', '#c89552');
    drawRich(line.slice(0, Math.floor(screen.shown * 28)), CW / 2, 555, 21, 840, 'center');
    drawRich('[Space] next   [Esc] skip', CW - 170, CH - 34, 13, 300, 'center', '#c8c0b0');
    if (screen.fade > 0) { ctx.fillStyle = `rgba(0,0,0,${Math.round(Math.min(1, screen.fade / 0.4) * 4) / 4})`; ctx.fillRect(0, 0, CW, CH); }
    hit(0, 0, CW, CH, () => { pressed.Space = true; });
  }
}
// the world's real colour spreading out from you: the world canvas is drawn again without its saturation filter,
// clipped to a growing circle (same as ColorWave.cs, which uses a second camera without post-processing)
function drawWave() {
  const [px, py] = toScreen(G.px, G.py);
  const maxR = Math.max(...[[0, 0], [CW, 0], [0, CH], [CW, CH]].map(([x, y]) => Math.hypot(x - px, y - py))) * 1.08;
  const g = Math.min(1, wave.t / wave.grow), r = maxR * (1 - (1 - g) * (1 - g));
  const after = wave.t - wave.grow - wave.hold, a = after > 0 ? Math.round((1 - Math.min(1, after / wave.fade)) * 4) / 4 : 1;
  ctx.save(); ctx.globalAlpha = a; ctx.imageSmoothingEnabled = false;
  ctx.beginPath(); ctx.arc(px, py, Math.max(1, r - 10), 0, Math.PI * 2); ctx.clip();
  ctx.drawImage(worldCanvas, 0, 0, CW, CH);
  ctx.restore();
  // dithered edge: a band of 4px blocks, fewer towards the outside
  if (g < 1 && r > 12) {
    ctx.save(); ctx.globalAlpha = a; const B = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]];
    for (let ring = 0; ring < 3; ring++) {
      const rr = r - 10 + ring * 4 + 2, n = Math.max(8, Math.floor(2 * Math.PI * rr / 4)), keep = 12 - ring * 4;
      for (let i = 0; i < n; i++) { const an = i / n * Math.PI * 2, x = Math.round((px + Math.cos(an) * rr) / 4) * 4, y = Math.round((py + Math.sin(an) * rr) / 4) * 4;
        if (B[(y / 4) & 3][(x / 4) & 3] < keep) ctx.drawImage(worldCanvas, x * worldCanvas.width / CW, y * worldCanvas.height / CH, 4 * worldCanvas.width / CW, 4 * worldCanvas.height / CH, x, y, 4, 4); }
    }
    ctx.restore();
  }
  // a few warm sparkles riding the edge, and (new season) a handful of petals or leaves
  const edgeA = g < 1 ? 1 : Math.max(0, 1 - (wave.t - wave.grow) / 0.4);
  wave.sparks.forEach(([ang, ph]) => {
    const an = ang + wave.t * 0.25, x = Math.round((px + Math.cos(an) * r * 0.97) / 2) * 2, y = Math.round((py - Math.sin(an) * r * 0.97) / 2) * 2;
    ctx.globalAlpha = Math.round(edgeA * (Math.sin(wave.t * 10 + ph) > 0.2 ? 1 : 0.5) * 4) / 4; ctx.fillStyle = '#fff6d8';
    ctx.fillRect(x - 6, y - 1, 12, 2); ctx.fillRect(x - 1, y - 6, 2, 12);
  });
  wave.leaves.forEach(l => { ctx.globalAlpha = a; ctx.fillStyle = l.col; const x = px + Math.cos(l.a) * l.d + l.vx * wave.t, y = py - Math.sin(l.a) * l.d + l.vy * wave.t; ctx.fillRect(Math.round(x / 2) * 2, Math.round(y / 2) * 2, 8, 5); });
  ctx.globalAlpha = 1;
}
function guideStep() {
  if (!unlocked('guide_on') || unlocked('guide_done')) return -1;
  if (G.day >= 2) return 3;
  const crops = Object.values(G.crops);
  if (!crops.length) return 0;
  if (!crops.some(c => c.watered)) return 1;
  return 2;
}
const GUIDE = [
  ['Till the plot right of the house and plant carrot seeds', '[1] Hoe, left click on the plot  ·  then [4] Carrot Seed, left click'],
  ['Water the seeds you planted', '[2] Watering Can, left click the seeds  ·  out of water? [E] at the well'],
  ['When it gets dark, go inside and sleep', 'Through the house door, [E] at the bed (from 18:00)'],
];
function guideTarget(step) {
  if (step === 0 || step === 1) { const p = (MAP.plots || []).find(p => p.startOpen); return p ? [(p.x0 + p.x1 + 1) / 2, p.y1 + 1.5] : null; }
  if (step === 2) return [DOOR[0], DOOR[1] + 1.6];
  return null;
}

// ------------------------------------------------------------------ K-1: diary, village broadcast, Village Head Park
function pickLine(day, opts) { return opts[((day % opts.length) + opts.length) % opts.length]; }
function diaryLines(f, day) {
  const lines = [];
  if (f.passedOut) lines.push(pickLine(day, ['I passed out in the field. Someone carried me home.', 'Everything went dark. I woke up at home, not knowing how.']));
  else if (f.delta >= 6) lines.push(pickLine(day, ['Today was a pretty good day.', 'A good day. I want to remember it.', 'The day went by gently.']));
  else if (f.delta >= 0) lines.push(pickLine(day, ["An ordinary day. That's fine too.", 'A quiet day.', "Nothing special happened. I'm still here."]));
  else lines.push(pickLine(day, ['A hard day.', 'Today felt heavy.', "I didn't take care of myself today."]));
  const notes = [];
  if (f.riteNote) notes.push(f.riteNote);
  if (f.wishLine) notes.push(f.wishLine);
  if (f.starved) notes.push(pickLine(day, ['I skipped meals again.', 'My stomach growled all afternoon.']));
  if (f.exhausted && !f.passedOut) notes.push(pickLine(day, ['I worked until I had nothing left. Like back in the city.', 'I pushed too hard again.']));
  if (f.lateNight) notes.push(pickLine(day, ['I stayed up far too late.', 'Midnight came and went.']));
  if (f.masil) notes.push(pickLine(day, ["I sat out with a neighbor in the evening. We didn't need to say much.", 'I heard someone\'s story tonight. I think they needed to tell it.']));
  if (f.pumasi) notes.push(pickLine(day, ["I helped a neighbor with their work. Tired body, light heart.", 'Working side by side, the time flew.']));
  if (f.saecham) notes.push(pickLine(day, ['We shared a meal in the middle of the day.', 'Food tastes better eaten together.']));
  if (f.talked > 0 && !f.masil && !f.saecham) notes.push(pickLine(day, ['I talked with the neighbors for a while.', 'Someone smiled at me today.']));
  if (f.rested) notes.push(pickLine(day, ['I sat down for a while and just watched. The wind was nice.', 'I let myself rest for a bit.']));
  if (f.warm) notes.push(pickLine(day, ['I lit the agungi. The floor was warm under me all night.', 'The warm floor melted something in me.']));
  if (f.harvested > 0) notes.push(pickLine(day, ['I picked something I grew with my own hands.', 'The harvest was small, but it was mine.']));
  if (f.meals >= 2) notes.push(pickLine(day, ['I ate properly, twice.', 'Warm food, eaten slowly.'])); else if (f.meals === 1) notes.push(pickLine(day, ['I ate a proper meal.', 'I remembered to eat.']));
  if (f.onTime && !f.passedOut) notes.push(pickLine(day, ['Going to bed early tonight.', 'Bed before midnight, for once.']));
  if (f.drank && notes.length < 2) notes.push(pickLine(day, ['The well water was cold and sweet.', 'I drank plenty of water.']));
  for (const n of notes) if (lines.length < 3) lines.push(n);
  return lines;
}
function diaryMood(d) { return d >= 6 ? 'My heart feels much lighter.' : d > 0 ? 'My heart feels a little lighter.' : d === 0 ? 'My heart is the same as yesterday.' : d > -6 ? 'My heart feels a little heavier.' : 'My heart feels heavy.'; }
function broadcastLines(n) {
  const body = [];
  if (n.day === 2) body.push('Someone has moved into the old empty house down the lane. Do say hello, everyone.');
  if (n.after > n.before) body.push(n.after === 1 ? 'The air has softened a lot. Looks like spring is on its way.' : n.after === 2 ? "It's getting properly warm. Drink plenty of water, everyone." : 'The mornings are crisp now. Autumn has come.');
  else if (n.after < n.before && !w2On()) body.push("A cold snap has come back. Dress warmly and don't push yourselves.");
  if (n.forestOpened) body.push('I hear the path up the back hill is open again.');
  if (n.lakeOpened) body.push('The reeds by the reservoir have cleared. You can walk down there now.');
  if (n.hillOpened) body.push('The lane up to Sunset Hill is open.');
  if (isMarketDay(n.day)) body.push('Today is market day. The stalls are up in the lane, so drop by.'); else if (daysUntilMarket(n.day) === 1) body.push('Tomorrow is market day. Get your things ready to sell.');
  if (n.rite) body.push(n.rite);
  if (n.snowing) body.push('Snow tonight made the roads slippery. Careful out there, especially our elders.'); else if (n.raining) body.push("It's raining, so keep your sauce jar lids closed.");
  if ((n.raining || n.snowing) && n.lidsOpen) body.push('And whoever left their jar lids open, close them quick!');
  if (n.mejuSeason && n.day >= 3 && n.day % 4 === 3) body.push('Winter is meju season. Soybeans and salt are at the corner store in the market lane.');
  if (n.helpWanted && n.day % 2 === 0) body.push({ steamer: 'Grandma Boksun at the mill could use a hand with her rice-cake steamer.', forge: "Dongsu's forge needs someone to work the bellows. Lend him a hand, eh?",
    sled: "Little Mina's looking for someone to push her sled on the stream.", briquettes: "The village hall needs its coal briquettes carried in. ...Yes, it's me asking.",
    sluice: 'The sluice wheel at the reservoir is rusted shut. Dongsu says it takes two.', freezer: 'Myeongsuk at Happy Mart is looking for someone handy with a rag.',
    weeds: "The road to the old branch school is all weeds. I'd be glad of a second sickle.", postbike: "Our new mail carrier can't make sense of the addresses. If you see a red motorbike, do help.",
    orchard: 'Boksun is off up Sunset Hill to look for a bench. Somebody walk with her, the hill is steep.', millwheel: "There may be a loud noise from the mill today. Don't be alarmed. Be glad.", forge_autumn: "Dongsu's daughter is home for the weekend. He'd like someone at the bellows. He won't say why.",
    sprout: "Mina is collecting fallen leaves for a blanket. For a tree. She'll explain.", sendoff: "Mina's parents take the bus back today. It'd be nice to have more hands waving.", closed: 'Myeongsuk at Happy Mart wants an opinion on her handwriting. Be kind.',
    schoolbell: "I need one more pair of arms by the school turn. It's a heavy one.", postbike_autumn: 'Our mail carrier is writing a book of addresses. If yours is hard to find, stop by the red motorbike.' }[n.helpWanted]);
  if (!body.length && n.day > 2 && n.day % 3 === 0) body.push('Nothing special today. Just make sure you all eat well.');
  return body.length ? ['Ahem, ahem. Attention, everyone in the village.', ...body, "That's all from your village head."] : [];
}
let broadcast = null;   // { lines, i, t }
function queueBroadcast(lines) { broadcast = lines.length ? { lines, i: 0, t: 0 } : null; if (broadcast) sfx('chime_broadcast', 0.9, 0); }
function updateBroadcast(dt, skip) {
  if (!broadcast || announce || dialogue || panel || screen || (G.scene !== 'farm' && G.scene !== 'market')) return;
  const line = broadcast.lines[broadcast.i]; broadcast.t += dt;
  const done = broadcast.t * 22 >= line.length;
  if (skip && !done) broadcast.t = line.length / 22 + 0.01;
  else if ((done && broadcast.t > line.length / 22 + 1.8 + line.length / 14) || (skip && done)) { broadcast.i++; broadcast.t = 0; if (broadcast.i >= broadcast.lines.length) broadcast = null; }
}
function drawBroadcast() {
  if (!broadcast || announce || dialogue || panel || screen || (G.scene !== 'farm' && G.scene !== 'market')) return;
  const line = broadcast.lines[broadcast.i], w = 560, x = CW / 2 - w / 2, y = 52;
  box(x, y, w, 72, 'rgba(20,14,11,0.96)', '#c89552');
  const ic = IMG['World/loudspeaker']; if (ic) ctx.drawImage(ic, x + 12, y + 12, 48, 48);
  drawRich('[#ffd84a]Village broadcast  ·  Village Head Park[/]', x + 72, y + 10, 13, w - 84);
  drawRich(line.slice(0, Math.floor(broadcast.t * 22)), x + 72, y + 30, 16, w - 84);
}
// ------------------------------------------------------------------ boot
function loop(t) {
  const dt = Math.min(0.05, (t - last) / 1000 || 0); last = t;
  update(dt); soundTick(dt); renderWorld(); renderUI();
  requestAnimationFrame(loop);
}
newGame();
const resumed = load();
if (G.scene === 'haggle' || G.scene === 'hill') { G.scene = 'farm'; G.px = 0.9; G.py = -2.0; }
G.clearedDebris = G.clearedDebris || []; G.debrisHits = G.debrisHits || {};   // saves from before the bigger farm
G.openPlots = G.openPlots || []; G.restedPlots = G.restedPlots || []; G.compostPoints = G.compostPoints || 0; G.compostReady = G.compostReady || 0;   // before the homestead
G.story.forest = Object.assign(newForest(), G.story.forest || {});             // saves from before the forest
G.story.lake = Object.assign(newLake(), G.story.lake || {});                   // saves from before the lake
G.story.hill = Object.assign(newHill(), G.story.hill || {});                   // saves from before Sunset Hill
if (G.scene === 'sunset' && !G.story.hill.open) { G.scene = 'farm'; G.px = 0.9; G.py = -2.0; }
if (G.scene === 'lake' && !G.story.lake.open) { G.scene = 'farm'; G.px = 0.9; G.py = -2.0; }
if (G.scene === 'forest' && !G.story.forest.open) { G.scene = 'farm'; G.px = 0.9; G.py = -2.0; }
if (G.story.spirit.found && !G.spirit) G.spirit = { x: G.px, y: G.py, vx: 0, pulse: 0 };
Promise.all([loadAll(), document.fonts ? document.fonts.ready : Promise.resolve()]).then(() => {
  renderWorld(); renderUI();
  $('start').onclick = () => {
    $('start').hidden = true; uiCanvas.focus(); sndInit();
    screen = { kind: 'title', sel: 0, confirm: false };
    requestAnimationFrame(t => { last = t; loop(t); });
  };
});
