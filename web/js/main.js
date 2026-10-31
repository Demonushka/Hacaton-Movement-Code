import { mountGame } from "./app.js";

mountGame({
  root: document.querySelector("#app"),
  canvas: document.querySelector("#world"),
  live: document.querySelector("#live"),
  emulator: document.querySelector("#emulator"),
  meters: document.querySelector("#meters"),
  vital: document.querySelector("#vital"),
});

if ("serviceWorker" in navigator) {
  navigator.serviceWorker.register("./sw.js").catch(() => {});
}
