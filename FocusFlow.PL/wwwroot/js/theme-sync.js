/* Syncs admin-selected theme & full visual palette across admin pages. */
(function () {
  "use strict";
  // Only the brand hue changes per accent. Surfaces, borders and radii always come
  // from tokens.css so every admin screen shares one set of neutrals.
  var THEMES = {
    amber: {
      dark:  { bg: "#171321", bg2: "#171321", s1: "#211A2D", s2: "#30263D", s3: "#30263D", br: "#3A304A", bs: "#3A304A", p: "#E59F28", p2: "#F7B955", ps: "rgba(247,185,85,.20)", ac: "#FCD98A", g1: "rgba(247,185,85,.32)", g2: "rgba(245,158,11,.12)" },
      light: { bg: "#F6F4FB", bg2: "#FFFFFF", s1: "#FFFFFF", s2: "#F2EDF9", s3: "#EFE8FD", br: "#E9E4F4", bs: "#F2EDF9", p: "#D97706", p2: "#F59E0B", ps: "rgba(217,119,6,.13)", ac: "#B45309", g1: "rgba(245,185,80,.26)", g2: "rgba(217,119,6,.12)" }
    },
    slate: {
      dark:  { bg: "#171321", bg2: "#171321", s1: "#211A2D", s2: "#30263D", s3: "#30263D", br: "#3A304A", bs: "#3A304A", p: "#0EA5E9", p2: "#5CC8FF", ps: "rgba(56,189,248,.18)", ac: "#7DD3FC", g1: "rgba(56,189,248,.30)", g2: "rgba(14,165,233,.12)" },
      light: { bg: "#F6F4FB", bg2: "#FFFFFF", s1: "#FFFFFF", s2: "#F2EDF9", s3: "#EFE8FD", br: "#E9E4F4", bs: "#F2EDF9", p: "#0284C7", p2: "#0EA5E9", ps: "rgba(2,132,199,.12)", ac: "#0369A1", g1: "rgba(245,205,130,.20)", g2: "rgba(14,165,233,.14)" }
    },
    mint: {
      dark:  { bg: "#171321", bg2: "#171321", s1: "#211A2D", s2: "#30263D", s3: "#30263D", br: "#3A304A", bs: "#3A304A", p: "#16A34A", p2: "#4ADE9A", ps: "rgba(74,222,154,.18)", ac: "#86EFAC", g1: "rgba(74,222,154,.30)", g2: "rgba(34,197,94,.12)" },
      light: { bg: "#F6F4FB", bg2: "#FFFFFF", s1: "#FFFFFF", s2: "#F2EDF9", s3: "#EFE8FD", br: "#E9E4F4", bs: "#F2EDF9", p: "#15803D", p2: "#22C55E", ps: "rgba(21,128,61,.12)", ac: "#166534", g1: "rgba(245,205,130,.20)", g2: "rgba(34,197,94,.14)" }
    }
  };
  function apply() {
    try {
      var mode = (localStorage.getItem("ff_admin_theme") || "light") === "light" ? "light" : "dark";
      var accent = localStorage.getItem("ff_admin_accent") || "purple";
      var s = document.body.style;
      document.body.classList.toggle("admin-light", mode === "light");
      if (accent === "purple" || !THEMES[accent]) {
        // Default accent: drop the inline overrides so tokens.css/aubergine.css drive the palette.
        ["--a-bg","--a-bg-2","--a-surface","--a-surface-2","--a-surface-3","--a-border","--a-border-soft",
         "--a-primary","--a-primary-2","--a-primary-soft","--a-accent","--a-bg-glow","--a-bg-glow-2"]
          .forEach(function (k) { s.removeProperty(k); });
        return;
      }
      var t = THEMES[accent][mode];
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
