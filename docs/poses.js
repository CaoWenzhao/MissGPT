const controls = document.querySelector(".controls");
const buttons = controls.querySelectorAll("button");
const poses = document.querySelectorAll(".model img");
const story = document.querySelector(".story");
let selected = 0;

async function changePose(index) {
  selected = index;
  try {
    await poses[index].decode();
  } catch {
    if (!poses[index].naturalWidth) return;
  }
  if (selected !== index) return;
  buttons.forEach((button, i) => {
    button.setAttribute("aria-pressed", String(index === i));
    poses[i].hidden = index !== i;
  });
  story.querySelector("small").textContent = "0" + (index + 1) + " / 03";
  story.querySelector("strong").textContent = buttons[index].dataset.title;
}

controls.hidden = false;
buttons.forEach((button, index) => {
  button.addEventListener("click", () => changePose(index));
});
