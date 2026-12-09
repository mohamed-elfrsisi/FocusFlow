/* Login page motion. Progressive enhancement: without GSAP or with reduced motion the page stays still and usable. */
(function () {
  "use strict";

  const root = document.getElementById("login-anim");
  if (!root) return;

  const reduce = window.matchMedia && window.matchMedia("(prefers-reduced-motion: reduce)").matches;
  const hasGsap = typeof window.gsap !== "undefined";
  const card = root.closest(".sl-card");
  const cta = root.querySelector(".login-cta");

  if (hasGsap && !reduce) {
    const gsap = window.gsap;

    const targets = [
      root.querySelector(".login-badge"),
      root.querySelector(".sl-h1"),
      root.querySelector(".sl-sub")
    ]
      .concat(Array.from(root.querySelectorAll(".sl-alert")))
      .concat([root.querySelector(".sl-oauth")])
      .concat(Array.from(root.querySelectorAll(".sl-field")))
      .concat([cta, root.querySelector(".sl-note")])
      .filter(Boolean);

    gsap.set(targets, { autoAlpha: 0, y: 26 });
    if (card) gsap.set(card, { autoAlpha: 0, y: 18, scale: 0.985, transformPerspective: 1000 });

    const tl = gsap.timeline({ defaults: { ease: "power3.out" } });
    if (card) tl.to(card, { autoAlpha: 1, y: 0, scale: 1, duration: 0.6 });
    tl.to(targets, { autoAlpha: 1, y: 0, duration: 0.55, stagger: 0.07 }, card ? "-=0.3" : 0);
    if (cta) tl.fromTo(cta, { scale: 0.96 }, { scale: 1, duration: 0.45, ease: "back.out(2.2)" }, "-=0.2");

    const orbs = root.querySelectorAll(".login-orb");
    orbs.forEach((orb, index) => {
      gsap.to(orb, {
        x: (index % 2 === 0 ? 1 : -1) * (18 + index * 8),
        y: (index % 2 === 0 ? -1 : 1) * (16 + index * 6),
        scale: 1.08,
        duration: 6 + index * 1.6,
        repeat: -1,
        yoyo: true,
        ease: "sine.inOut",
        delay: index * 0.3
      });
    });

    if (card && window.matchMedia("(pointer: fine)").matches) {
      card.addEventListener("pointermove", (event) => {
        const rect = card.getBoundingClientRect();
        const dx = (event.clientX - rect.left) / rect.width - 0.5;
        const dy = (event.clientY - rect.top) / rect.height - 0.5;
        gsap.to(card, {
          rotationY: dx * 7,
          rotationX: -dy * 7,
          transformPerspective: 1000,
          transformOrigin: "center",
          duration: 0.4,
          ease: "power2.out"
        });
      });
      card.addEventListener("pointerleave", () => {
        gsap.to(card, { rotationX: 0, rotationY: 0, duration: 0.6, ease: "power3.out" });
      });
    }

    if (cta) {
      cta.addEventListener("mouseenter", () => gsap.to(cta, { scale: 1.02, duration: 0.2, ease: "power2.out" }));
      cta.addEventListener("mouseleave", () => gsap.to(cta, { scale: 1, duration: 0.25, ease: "power2.out" }));
    }

    const form = root.querySelector("form");
    if (form) {
      form.addEventListener("submit", () => {
        if (cta && !cta.disabled) gsap.to(cta, { scale: 0.98, duration: 0.1, yoyo: true, repeat: 1 });
      });
    }
  }
})();
