/* Syncs admin-selected theme & full visual palette across admin pages. */
(function () {
  "use strict";
  var THEMES = {
    purple: {
      dark:  { bg: "#1A1D21", bg2: "#141619", s1: "#222529", s2: "#2A2D32", s3: "#30343A", br: "#383B40", bs: "#2E3237", p: "#611F69", p2: "#7C3085", ps: "rgba(124,48,133,.20)", ac: "#ECB22E", g1: "rgba(97,31,105,.35)", g2: "rgba(124,48,133,.14)" },
      light: { bg: "#F8F4EC", bg2: "#FFFDF8", s1: "#FFFDF8", s2: "#F3EDE0", s3: "#EBE2D0", br: "#E6DEC9", bs: "#EFE8D8", p: "#5B5BD6", p2: "#6C63FF", ps: "rgba(91,91,214,.12)", ac: "#D97706", g1: "rgba(245,196,105,.22)", g2: "rgba(108,99,255,.10)" }
    },
    amber: {
      dark:  { bg: "#0F0B07", bg2: "#140F0A", s1: "#1B140E", s2: "#221911", s3: "#2B2016", br: "#3B2C1D", bs: "#2F2317", p: "#E59F28", p2: "#F7B955", ps: "rgba(247,185,85,.20)", ac: "#FCD98A", g1: "rgba(247,185,85,.32)", g2: "rgba(245,158,11,.12)" },
      light: { bg: "#FAF4E8", bg2: "#FFFDF7", s1: "#FFFDF7", s2: "#F5EBDA", s3: "#ECE0C8", br: "#E6D6B8", bs: "#EFE3CC", p: "#D97706", p2: "#F59E0B", ps: "rgba(217,119,6,.13)", ac: "#B45309", g1: "rgba(245,185,80,.26)", g2: "rgba(217,119,6,.12)" }
    },
    slate: {
      dark:  { bg: "#060B14", bg2: "#0A111E", s1: "#0E1726", s2: "#131F33", s3: "#192840", br: "#223654", bs: "#1B2B44", p: "#0EA5E9", p2: "#5CC8FF", ps: "rgba(56,189,248,.18)", ac: "#7DD3FC", g1: "rgba(56,189,248,.30)", g2: "rgba(14,165,233,.12)" },
      light: { bg: "#F6F5EE", bg2: "#FDFCF8", s1: "#FDFCF8", s2: "#ECEFE9", s3: "#E1E7E0", br: "#D7DFD8", bs: "#E5EAE5", p: "#0284C7", p2: "#0EA5E9", ps: "rgba(2,132,199,.12)", ac: "#0369A1", g1: "rgba(245,205,130,.20)", g2: "rgba(14,165,233,.14)" }
    },
    mint: {
      dark:  { bg: "#06100C", bg2: "#091611", s1: "#0D1D16", s2: "#12261D", s3: "#183126", br: "#204233", bs: "#1A3529", p: "#16A34A", p2: "#4ADE9A", ps: "rgba(74,222,154,.18)", ac: "#86EFAC", g1: "rgba(74,222,154,.30)", g2: "rgba(34,197,94,.12)" },
      light: { bg: "#F6F6ED", bg2: "#FCFDF8", s1: "#FCFDF8", s2: "#EBF1E5", s3: "#DFEAD6", br: "#D2E0C8", bs: "#E3ECE0", p: "#15803D", p2: "#22C55E", ps: "rgba(21,128,61,.12)", ac: "#166534", g1: "rgba(245,205,130,.20)", g2: "rgba(34,197,94,.14)" }
    }
  };
  function apply() {
    try {
      var mode = (localStorage.getItem("ff_admin_theme") || "light") === "light" ? "light" : "dark";
      var accent = localStorage.getItem("ff_admin_accent") || "purple";
      var t = (THEMES[accent] || THEMES.purple)[mode];
      var s = document.body.style;
      document.body.classList.toggle("admin-light", mode === "light");
      s.setProperty("--a-bg", t.bg);
      s.setProperty("--a-bg-2", t.bg2);
      s.setProperty("--a-surface", t.s1);
      s.setProperty("--a-surface-2", t.s2);
      s.setProperty("--a-surface-3", t.s3);
      s.setProperty("--a-border", t.br);
      s.setProperty("--a-border-soft", t.bs);
      s.setProperty("--a-primary", t.p);
      s.setProperty("--a-primary-2", t.p2);
      s.setProperty("--a-primary-soft", t.ps);
      s.setProperty("--a-accent", t.ac);
      s.setProperty("--a-bg-glow", t.g1);
      s.setProperty("--a-bg-glow-2", t.g2);
    } catch (e) {}
  }
  window.AdminThemeSync = { apply: apply };
  if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", apply);
  else apply();
})();
