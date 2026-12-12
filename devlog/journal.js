const photos = [
  ["river", "The river bend", "Alden looks down the valley towards a village as deer pass by the river."],
  ["lake", "An island of its own", "A small wooded island sits in a turquoise lake fringed by amber trees."],
  ["village", "The village at dusk", "Mara waits by the fire outside three warmly lit houses."],
  ["alden", "Alden Wayfarer", "Alden, the bearded first explorer, stands on a grassy slope."],
  ["home", "A place to come back to", "The last of the daylight falls on a timber homestead beside the river."],
  ["wanderer", "One more bend", "Alden pauses at the edge of the woods in the evening light."]
];

const entries = [
  ["first-explorer", 3, "The first explorer", "Meet the cast", `
    <p>Alden Wayfarer’s first job was to stand on a hill while we checked whether his feet went through it.</p>
    <p>Every game needs somebody to go first. Somebody has to walk into a river to find out where swimming starts. Somebody has to spend an evening facing a tree while the people making the game argue about the colour of the sky.</p>
    <p>We gave our test dummy a name. Somewhere between the first river crossing and the first night in a cabin, we started wondering what he’d think of the place.</p>
    <blockquote>“The village is just across the river. I know this because I’ve been looking at it for an hour. Still looking for the shallow bit.”<br>— Alden’s field notebook</blockquote>
    <p>So here’s his new job. Alden is the first explorer of the worlds of <em>Wayfarer’s Wake</em>. While we build the game, you’ll see him in these pages, wearing that blue shirt through some deeply questionable weather.</p>
    <p>He’ll stay with us throughout development. In the finished game, you won’t play as Alden. Who you become and where you go will be up to you.</p>
    <p>He did get there first, though. He’s quite keen that we mention that.</p>`],
  ["six-lands", 1, "Six reasons to get lost", "The wilderness", `
    <p>For a little while, you could walk over a ridge, find a river, walk over another ridge, and find what felt very much like the same river. The deer were keeping quiet about it.</p>
    <p>We wanted to be able to give someone directions by describing the land. “Follow the water until you see the island. Turn left at the golden trees.” So we’ve been changing what waits beyond each bend.</p>
    <p>There are now six kinds of country to explore. Deer wander the dark evergreens of <em>Pinewood</em> and the coppery groves of <em>Amberwood</em>. Out in <em>Sunmeadow</em>, you can watch kestrels circle over wildflowers.</p>
    <p>In the <em>Fen</em>, look for frogs in the reeds and herons over the shallows. Give the rocks in <em>Redrock</em> a second glance. Some of them have tails. And up in <em>Frostfell</em>, good luck finding a white hare against the snow.</p>
    <p>Our favourite discovery so far is a little island in a lake beyond the first valley. It has a few trees, a strip of beach, and almost enough room for somebody who claims to want a quiet life.</p>
    <p>Next we want to give rivers a proper journey of their own, from high ground through lakes and valleys. Somewhere along the way we’ll have to find Alden a dry pair of boots.</p>`],
  ["warm-window", 2, "A light across the water", "Life in the valley", `
    <p>There’s a moment just before dark when you can still see the shape of the hills, but the brightest thing in the valley is a window on the far bank. That’s the moment we want you to change your plans.</p>
    <p>Maybe you meant to follow the river north. Now you’re wondering who lives over there.</p>
    <p>In our early build, it’s Mara. She’ll trade you timber and stone for a couple of meals. If you’d rather stay on your side of the water, a single tree gives you enough wood for a lean-to.</p>
    <p>We’ve been testing what happens when you keep coming back. You can turn that shelter into a cabin, then a homestead with a porch. The tree you cut down stays a stump. The berries on the porch come back every morning. Breakfast has never been quite so close to the front door.</p>
    <blockquote>“Spent the day choosing a view for the porch. Built the porch. Spent the evening on the porch. A very productive day.”<br>— Alden’s field notebook</blockquote>
    <p>One day we want to cross that river and find that Mara’s village has had a busy week of its own. Maybe a caravan is late and she needs food more than usual. Maybe a neighbour has opened a better shop.</p>
    <p>For now, we’re happy the light made us cross the river.</p>`]
];

const $ = selector => document.querySelector(selector);
const reader = $("#reader"), viewer = $("#viewer");
let scene = 0;
function selectPhoto(n) {
  scene = (n + photos.length) % photos.length;
  const [file, caption, alt] = photos[scene];
  const target = viewer.open ? $("#viewer img") : $(".heroPhoto");
  target.src = "images/" + file + ".webp";
  target.alt = alt;
  if (viewer.open) $("#viewer span").textContent = caption + "  ·  " + (scene + 1) + " / " + photos.length;
  else $("#scene").textContent = caption;
}
let previousScene;
function openPhoto(n) {
  previousScene = scene;
  viewer.showModal();
  selectPhoto(n);
}
viewer.onclose = () => selectPhoto(previousScene);
$(".showPhoto").onclick = () => openPhoto(scene);
photos.forEach(([file, caption, alt], i) => {
  const button = document.createElement("button");
  button.setAttribute("aria-label", "View " + caption);
  button.innerHTML = '<img src="images/' + file + '.webp" alt="' + alt + '">';
  button.onclick = () => openPhoto(i);
  $(".grid").append(button);
});
document.querySelectorAll("[data-step]").forEach(b => b.onclick = () => selectPhoto(scene + Number(b.dataset.step)));
document.addEventListener("keydown", e => {
  if (!viewer.open) return;
  if (e.key === "ArrowLeft") selectPhoto(scene - 1);
  if (e.key === "ArrowRight") selectPhoto(scene + 1);
});
function readEntry() {
  const index = entries.findIndex(item => "#" + item[0] === location.hash);
  if (index < 0) { if (reader.open) reader.close(); return; }
  const [, photo, title, category, story] = entries[index];
  const next = entries[index + 1];
  $("article").innerHTML = `<img src="images/${photos[photo][0]}.webp" alt="${photos[photo][2]}">
    <section><small>${category} · 12 December 2026</small><h2 id="storytitle">${title}</h2>${story}
    <a href="#${next ? next[0] : 'journal'}">${next ? 'Next entry · ' + next[2] + ' →' : 'Back to all field notes ↑'}</a></section>`;
  if (!reader.open) reader.showModal();
  reader.scrollTop = 0;
  $("#reader .close").focus({preventScroll:true});
}
reader.onclose = () => {
  if (entries.some(item => "#" + item[0] === location.hash))
    history.replaceState(null, "", location.pathname + location.search);
};
for (const modal of [viewer, reader]) {
  modal.querySelector(".close").onclick = () => modal.close();
  modal.onclick = e => {
    const r = modal.getBoundingClientRect();
    if (e.target === modal && (e.clientX < r.left || e.clientX > r.right || e.clientY < r.top || e.clientY > r.bottom)) modal.close();
  };
}
window.addEventListener("hashchange", readEntry);
readEntry();
