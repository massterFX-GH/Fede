// Sótano 6 — workaround for Unity 6000.7.0f1 WebGL + native JSPI.
// On touchstart/touchend the engine runs a pending frame inside the touch handler
// by calling JS_CallAsLongAsNoExceptionsSeen (a WebAssembly.Suspending import)
// outside any WebAssembly.promising() boundary. Browsers with native JSPI
// (recent iOS Safari, Chrome) throw "function called outside of a promising()
// context" / "SuspendError" and the game stops.
// Hiding native JSPI makes Unity use its built-in identity emulation
// (WebAssembly.JSPI_emulated), the same path Firefox and older Safari use.
// Cost: none for this game (WebGL2, no sync GPU readback / CaptureScreenshot).
(function () {
  if (typeof WebAssembly === "undefined") return;
  if (!WebAssembly["promising"] || WebAssembly["JSPI_emulated"]) return;
  try { delete WebAssembly["promising"]; } catch (e) {}
  try { delete WebAssembly["Suspending"]; } catch (e) {}
  if (WebAssembly["promising"]) {
    try { WebAssembly["promising"] = undefined; } catch (e) {}
  }
})();
