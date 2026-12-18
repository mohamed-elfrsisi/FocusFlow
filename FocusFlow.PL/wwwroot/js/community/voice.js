/* Voice channels and screen sharing over WebRTC (full mesh). The hub only relays signaling messages. */
(function () {
  "use strict";

  /** Translate a UI key; extra arguments fill {0}, {1}, ... in the string. */
  function T(key) {
    return window.FocusFlowI18n ? window.FocusFlowI18n.t.apply(null, arguments) : key;
  }
  const C = window.Community;
  const peers = new Map();         // remote connectionId -> peer
  const voice = (C.voice = { channelId: null, selfId: null, muted: false, sharing: false, localStream: null, screenStream: null });
  const audioHost = () => document.getElementById("cm-audio");

  const send = (target, kind, payload) => C.hub.invoke("SendVoiceSignal", target, kind, JSON.stringify(payload))
    .then((result) => {
      if (result && result.ok === false) console.warn("Voice signal rejected:", kind, result.error);
      return result;
    })
    .catch((error) => {
      console.warn("Voice signal failed:", kind, error);
      return { ok: false };
    });
  const pushState = () => C.hub.invoke("SetVoiceState", voice.muted, voice.sharing);

  /* The mesh encodes the screen once per peer, so both the capture and every screen sender are
     capped. An uncapped share starves a home uplink and the peers that never receive a decodable
     frame stay black while the sharer's own preview (the raw capture) looks perfect. */
  const SCREEN_CAPTURE = { frameRate: { max: 15 }, width: { max: 1920 }, height: { max: 1080 } };
  const SCREEN_MAX_BITRATE = 1500000;

  function createPeer(remoteId, userId) {
    const pc = new RTCPeerConnection({ iceServers: C.state.config.iceServers.map((s) => ({ urls: s.urls, username: s.username || undefined, credential: s.credential || undefined })) });
    const peer = { pc, userId, polite: voice.selfId < remoteId, makingOffer: false, ignoreOffer: false, screenSenders: [] };
    peers.set(remoteId, peer);
    voice.localStream.getTracks().forEach((track) => pc.addTrack(track, voice.localStream));
    if (voice.screenStream) voice.screenStream.getTracks().forEach((track) => peer.screenSenders.push(pc.addTrack(track, voice.screenStream)));

    pc.onicecandidate = (event) => { if (event.candidate) send(remoteId, "ice", event.candidate); };
    pc.onnegotiationneeded = async () => {
      try {
        peer.makingOffer = true;
        await pc.setLocalDescription();
        await send(remoteId, "description", pc.localDescription);
      } catch (error) { console.error("Negotiation failed", error); }
      finally { peer.makingOffer = false; }
    };
    pc.ontrack = (event) => {
      const stream = event.streams[0] || new MediaStream([event.track]);
      if (event.track.kind === "audio") {
        const audio = UI.el("audio", { autoplay: true, dataset: { peer: remoteId } });
        audio.srcObject = stream;
        audioHost().appendChild(audio);
        audio.play().catch(() => {});
      } else {
        C.emit("RemoteVideo", { connectionId: remoteId, userId, stream });
        const cleanup = () => C.emit("RemoteVideoEnded", { connectionId: remoteId });
        event.track.addEventListener("ended", cleanup);
        stream.addEventListener("removetrack", cleanup);
      }
    };
    pc.onconnectionstatechange = () => {
      if (pc.connectionState === "connected") { peer.recoveries = 0; return; }
      if (pc.connectionState === "failed") { restartPeer(remoteId, peer); return; }
      if (pc.connectionState === "closed") closePeer(remoteId);
    };
    pc.onsignalingstatechange = () => { if (pc.signalingState === "stable") capPeerScreen(peer); };
    return peer;
  }

  function closePeer(remoteId) {
    const peer = peers.get(remoteId);
    if (!peer) return;
    peers.delete(remoteId);
    try { peer.pc.close(); } catch { /* already closed */ }
    audioHost().querySelectorAll('[data-peer="' + remoteId + '"]').forEach((node) => node.remove());
    C.emit("RemoteVideoEnded", { connectionId: remoteId });
  }

  /* A pair that cannot be punched through still fires ontrack from the SDP alone, so the peer
     keeps a black tile. Restart ICE twice before giving up on the participant. */
  function restartPeer(remoteId, peer) {
    peer.recoveries = (peer.recoveries || 0) + 1;
    if (peer.recoveries > 2) { closePeer(remoteId); return; }
    console.warn("Voice connection failed, restarting ICE (attempt " + peer.recoveries + ")");
    try { peer.pc.restartIce(); } catch (error) { console.warn("ICE restart failed", error); closePeer(remoteId); }
  }

  /** Keep each screen sender inside a bitrate the sharer's uplink can actually carry. */
  function capPeerScreen(peer) {
    peer.screenSenders.forEach((sender) => {
      try {
        const parameters = sender.getParameters();
        if (!parameters.encodings || !parameters.encodings.length) return;
        parameters.encodings.forEach((encoding) => { encoding.maxBitrate = SCREEN_MAX_BITRATE; });
        parameters.degradationPreference = "maintain-resolution";
        sender.setParameters(parameters).catch((error) => console.warn("Screen sender parameters rejected", error));
      } catch (error) { console.warn("Screen sender parameters unavailable", error); }
    });
  }

  C.on("VoiceSignal", async ({ fromConnectionId, fromUserId, kind, data }) => {
    if (!voice.channelId) return;
    const peer = peers.get(fromConnectionId) || createPeer(fromConnectionId, fromUserId);
    const { pc } = peer;
    try {
      const payload = JSON.parse(data);
      if (kind === "description") {
        const collision = payload.type === "offer" && (peer.makingOffer || pc.signalingState !== "stable");
        peer.ignoreOffer = !peer.polite && collision;
        if (peer.ignoreOffer) return;
        await pc.setRemoteDescription(payload);
        if (payload.type === "offer") {
          await pc.setLocalDescription();
          await send(fromConnectionId, "description", pc.localDescription);
        }
      } else if (kind === "ice") {
        try { await pc.addIceCandidate(payload); } catch (error) { if (!peer.ignoreOffer) console.warn("ICE candidate rejected", error); }
      }
    } catch (error) { console.error("Voice signal failed", error); }
  });

  C.on("VoiceStateChanged", ({ teamId, channelId, participants }) => {
    if (teamId !== C.state.teamId) return;
    C.state.voice[channelId] = participants;
    if (!participants.length) delete C.state.voice[channelId];
    if (voice.channelId === channelId) {
      const present = new Set(participants.map((p) => p.connectionId));
      [...peers.keys()].forEach((id) => { if (!present.has(id)) closePeer(id); });
    }
    C.emit("Voice");
  });

  voice.join = async function (channel) {
    if (voice.channelId === channel.channelId) return;
    if (voice.channelId) await voice.leave(true);
    if (!navigator.mediaDevices || !navigator.mediaDevices.getUserMedia || typeof RTCPeerConnection === "undefined") {
      UI.toast(T("Voice.NoSupport"), "error");
      return;
    }
    try {
      voice.localStream = await navigator.mediaDevices.getUserMedia({ audio: { echoCancellation: true, noiseSuppression: true, autoGainControl: true } });
    } catch {
      UI.toast(T("Voice.NoMic"), "error");
      return;
    }
    const result = await C.hub.invoke("JoinVoice", C.state.teamId, channel.channelId);
    if (!result.ok) {
      voice.localStream.getTracks().forEach((t) => t.stop());
      voice.localStream = null;
      UI.toast(result.error || T("Voice.CouldNotJoin"), "error");
      return;
    }
    voice.channelId = channel.channelId;
    voice.selfId = result.selfConnectionId;
    voice.muted = false;
    result.participants.forEach((p) => { if (!peers.has(p.connectionId)) createPeer(p.connectionId, p.userId); });
    C.emit("VoiceSelf");
  };

  voice.leave = async function (silent) {
    if (!voice.channelId) return;
    if (voice.sharing) stopScreen(true);
    [...peers.keys()].forEach(closePeer);
    if (voice.localStream) voice.localStream.getTracks().forEach((t) => t.stop());
    voice.localStream = null;
    voice.channelId = null;
    voice.muted = false;
    if (!silent || C.hub.isConnected()) await C.hub.invoke("LeaveVoice");
    C.emit("VoiceSelf");
  };

  voice.toggle = (channel) => (voice.channelId === channel.channelId ? voice.leave() : voice.join(channel));

  voice.toggleMute = function () {
    if (!voice.localStream) return;
    voice.muted = !voice.muted;
    voice.localStream.getAudioTracks().forEach((track) => { track.enabled = !voice.muted; });
    pushState();
    C.emit("VoiceSelf");
  };

  function stopScreen(quiet) {
    if (!voice.screenStream) return;
    voice.screenStream.getTracks().forEach((track) => track.stop());
    peers.forEach((peer) => {
      peer.screenSenders.forEach((sender) => { try { peer.pc.removeTrack(sender); } catch { /* peer closed */ } });
      peer.screenSenders = [];
    });
    voice.screenStream = null;
    voice.sharing = false;
    C.emit("RemoteVideoEnded", { connectionId: "self" });
    if (!quiet) { pushState(); C.emit("VoiceSelf"); }
  }

  voice.toggleScreen = async function () {
    if (!voice.channelId) return;
    if (voice.sharing) { stopScreen(false); return; }
    if (!navigator.mediaDevices || !navigator.mediaDevices.getDisplayMedia) {
      UI.toast(T("Voice.NoScreenShare"), "error");
      return;
    }
    try {
      voice.screenStream = await navigator.mediaDevices.getDisplayMedia({ video: SCREEN_CAPTURE, audio: false });
    } catch { return; /* the user cancelled the picker */ }
    const screenTrack = voice.screenStream.getVideoTracks()[0];
    if (screenTrack) screenTrack.contentHint = "detail";
    voice.sharing = true;
    peers.forEach((peer) => {
      voice.screenStream.getTracks().forEach((track) => peer.screenSenders.push(peer.pc.addTrack(track, voice.screenStream)));
      capPeerScreen(peer);
    });
    voice.screenStream.getVideoTracks()[0].addEventListener("ended", () => stopScreen(false));
    C.emit("RemoteVideo", { connectionId: "self", userId: C.me().userId, stream: voice.screenStream, local: true });
    pushState();
    C.emit("VoiceSelf");
  };

  C.on("Reconnected", () => {
    if (voice.channelId) { voice.leave(true); UI.toast(T("Voice.Disconnected"), "error"); }
  });
  window.addEventListener("beforeunload", () => { if (voice.channelId) C.hub.invoke("LeaveVoice"); });

  /* The dock's styles live in their own namespaced file (voice-controls.css) so they never
     collide with community.css. It is linked from Teams.cshtml, and also added here when the
     page was not rebuilt yet, so dropping the files in and reloading is enough. */
  (function ensureVoiceStyles() {
    if (document.querySelector('link[rel="stylesheet"][href*="voice-controls.css"]')) return;
    const anchor = document.querySelector('link[rel="stylesheet"][href*="/css/community.css"]');
    const link = document.createElement("link");
    link.id = "ff-voice-controls-css";
    link.rel = "stylesheet";
    link.href = anchor ? anchor.getAttribute("href").replace(/community\.css(\?.*)?$/, "voice-controls.css") : "/css/voice-controls.css";
    document.head.appendChild(link);
  })();

  /* ---- control icons ---- */
  /* 24px grid, stroked with currentColor so the same icon works on any state colour. */
  const ICON_PATHS = {
    mic: '<rect x="9" y="3" width="6" height="10" rx="3"/><path d="M6 11a6 6 0 0 0 12 0"/><path d="M12 17v4"/><path d="M8.5 21h7"/>',
    micOff: '<rect x="9" y="3" width="6" height="10" rx="3" fill="currentColor"/><path d="M12 17v4"/><path d="M8.5 21h7"/><path d="M4.4 4.4 19.6 19.6"/>',
    screen: '<rect x="3" y="4.5" width="18" height="12" rx="2.2"/><path d="M9 20h6"/><path d="M12 16.6V20"/>',
    screenOff: '<rect x="3" y="4.5" width="18" height="12" rx="2.2"/><path d="M9 20h6"/><path d="M12 16.6V20"/><path d="M4 3.2 20 21"/>',
    hangup: '<path d="M4.7 14.4c4.1-3.4 10.5-3.4 14.6 0l1.2-1.9c.5-.8.3-1.9-.5-2.4A15.2 15.2 0 0 0 12 7.6c-3.1 0-6.1 1-8 2.5-.8.6-1 1.6-.5 2.4z"/><path d="M9.6 13.2 8.9 17"/><path d="M14.4 13.2 15.1 17"/>'
  };

  function svgIcon(name, className) {
    const svg = document.createElementNS("http://www.w3.org/2000/svg", "svg");
    svg.setAttribute("viewBox", "0 0 24 24");
    svg.setAttribute("fill", "none");
    svg.setAttribute("stroke", "currentColor");
    svg.setAttribute("stroke-width", "1.9");
    svg.setAttribute("stroke-linecap", "round");
    svg.setAttribute("stroke-linejoin", "round");
    svg.setAttribute("aria-hidden", "true");
    svg.setAttribute("focusable", "false");
    if (className) svg.setAttribute("class", className);
    svg.innerHTML = ICON_PATHS[name] || "";
    return svg;
  }

  /** The resx voice labels start with an emoji; the drawn icon replaces it in the visible label. */
  function iconLabel(key) {
    return String(T(key) || "").replace(/^[^\p{L}\p{N}]+/u, "").trim();
  }

  /* ---- stage + dock UI ---- */
  C.mountVoiceUi = function () {
    const dock = document.getElementById("cm-voice-dock");
    const stage = document.getElementById("cm-stage");
    const videos = new Map();
    let mobileBar = null;

    function renderMobileBar() {
      if (!mobileBar) {
        mobileBar = UI.el("div", { id: "m-voicebar", class: "m-voicebar", "aria-live": "polite" });
        document.body.appendChild(mobileBar);
      }
      UI.clear(mobileBar);
      if (!(window.MobileNav && MobileNav.isMobile()) || !voice.channelId) {
        mobileBar.classList.remove("show");
        return;
      }
      const channel = C.channel(voice.channelId);
      const muteLabel = iconLabel(voice.muted ? "Voice.Unmute" : "Voice.Mute");
      const mute = UI.el("button", {
        type: "button",
        class: "m-voicebar-btn" + (voice.muted ? " is-muted" : ""),
        title: muteLabel,
        "aria-label": muteLabel,
        "aria-pressed": voice.muted ? "true" : "false"
      }, [svgIcon(voice.muted ? "micOff" : "mic")]);
      mute.addEventListener("click", voice.toggleMute);
      const leaveLabel = iconLabel("Voice.Leave");
      const leave = UI.el("button", { type: "button", class: "m-voicebar-btn is-leave", title: leaveLabel, "aria-label": leaveLabel }, [svgIcon("hangup")]);
      leave.addEventListener("click", () => voice.leave());
      const count = (C.state.voice[voice.channelId] || []).length;
      mobileBar.append(
        UI.el("div", { class: "m-voicebar-main" }, [
          UI.el("div", { class: "m-voicebar-title", text: "🔊 " + (channel ? channel.name : "") }),
          UI.el("div", { class: "m-voicebar-sub" }, [
            // The count sentence is still English until it has a resx key; isolate it so
            // Arabic keeps the right-to-left order instead of flipping the number.
            UI.el("span", { dir: "ltr", text: count + (count === 1 ? " person connected" : " people connected") }),
            voice.muted ? UI.el("span", { text: " · " + T("Voice.Muted") }) : null
          ])
        ]),
        mute,
        leave
      );
      mobileBar.classList.add("show");
    }

    function renderDock() {
      UI.clear(dock);
      dock.hidden = !voice.channelId;
      stage.hidden = !voice.channelId;
      if (!voice.channelId) { UI.clear(stage); videos.clear(); return; }
      const channel = C.channel(voice.channelId);
      const name = channel ? channel.name : "";

      const head = UI.el("div", { class: "ffv-head" }, [
        UI.el("span", { class: "ffv-live", "aria-hidden": "true" }),
        UI.el("span", { class: "ffv-chan", title: name }, [
          UI.el("span", { class: "ffv-chan-ico", "aria-hidden": "true", text: "🔊" }),
          UI.el("span", { class: "ffv-chan-name", text: name })
        ])
      ]);

      // Always rendered, so the dock never changes height when a state toggles.
      const status = UI.el("div", { class: "ffv-status", role: "status", "aria-live": "polite" });
      if (voice.muted) status.appendChild(UI.el("span", { class: "ffv-chip is-muted" }, [svgIcon("micOff"), UI.el("span", { text: T("Voice.Muted") })]));
      if (voice.sharing) status.appendChild(UI.el("span", { class: "ffv-chip is-sharing" }, [svgIcon("screen"), UI.el("span", { text: T("Voice.SharingScreen") })]));

      const muteLabel = iconLabel(voice.muted ? "Voice.Unmute" : "Voice.Mute");
      const mute = UI.el("button", {
        type: "button",
        class: "ffv-btn" + (voice.muted ? " is-muted" : ""),
        title: muteLabel,
        "aria-label": muteLabel,
        "aria-pressed": voice.muted ? "true" : "false"
      }, [UI.el("span", { class: "ffv-ico", "aria-hidden": "true" }, [svgIcon(voice.muted ? "micOff" : "mic")]), UI.el("span", { class: "ffv-txt", text: muteLabel })]);
      mute.addEventListener("click", voice.toggleMute);

      const shareLabel = iconLabel(voice.sharing ? "Voice.StopShare" : "Voice.ShareScreen");
      const share = UI.el("button", {
        type: "button",
        class: "ffv-btn" + (voice.sharing ? " is-sharing" : ""),
        title: shareLabel,
        "aria-label": shareLabel,
        "aria-pressed": voice.sharing ? "true" : "false"
      }, [UI.el("span", { class: "ffv-ico", "aria-hidden": "true" }, [svgIcon(voice.sharing ? "screenOff" : "screen")]), UI.el("span", { class: "ffv-txt", text: shareLabel })]);
      share.addEventListener("click", voice.toggleScreen);

      const leaveLabel = iconLabel("Voice.Leave");
      const leave = UI.el("button", { type: "button", class: "ffv-btn ffv-leave", title: leaveLabel, "aria-label": leaveLabel }, [
        UI.el("span", { class: "ffv-ico", "aria-hidden": "true" }, [svgIcon("hangup")]),
        UI.el("span", { class: "ffv-txt", text: leaveLabel })
      ]);
      leave.addEventListener("click", () => voice.leave());

      dock.appendChild(UI.el("div", { class: "ffv" }, [head, status, UI.el("div", { class: "ffv-grid" }, [mute, share]), leave]));
      renderStage();
      renderMobileBar();
    }

    function renderStage() {
      stage.querySelectorAll(".cm-tiles").forEach((node) => node.remove());
      const people = C.state.voice[voice.channelId] || [];
      stage.prepend(UI.el("div", { class: "cm-tiles" }, people.map((p) => UI.el("div", { class: "cm-tile" }, [
        UI.avatarElement({ userId: p.userId, name: p.name }, "avatar-sm"),
        UI.el("span", { text: p.name + (C.isMe(p.userId) ? " (you)" : "") }),
        p.isSharingScreen ? UI.el("span", { title: T("Voice.SharingScreen"), text: "🖥" }) : null,
        p.isMuted ? UI.el("span", { title: T("Voice.Muted"), text: "🔇" }) : null
      ]))));
    }

    C.on("VoiceSelf", renderDock);
    window.addEventListener("resize", renderMobileBar);
    C.on("Voice", () => {
      if (!voice.channelId) return;
      (C.state.voice[voice.channelId] || []).forEach((p) => {
        if (!p.isSharingScreen && videos.has(p.connectionId)) { videos.get(p.connectionId).remove(); videos.delete(p.connectionId); }
      });
      renderStage();
      renderMobileBar();
    });
    C.on("RemoteVideo", ({ connectionId, userId, stream, local }) => {
      if (videos.has(connectionId)) videos.get(connectionId).remove();
      const video = UI.el("video", { autoplay: true, playsinline: true, muted: !!local });
      video.srcObject = stream;
      if (!local && video.play) video.play().catch((error) => console.warn("Remote screen could not autoplay", error));
      const label = (C.state.members.find((m) => m.userId === userId) || {}).name || "Someone";
      const full = UI.el("button", { type: "button", class: "btn btn-sm btn-ghost", text: "⛶" });
      full.addEventListener("click", () => video.requestFullscreen && video.requestFullscreen());
      const tile = UI.el("div", { class: "cm-screen" }, [video, UI.el("div", { class: "cm-screen-bar" }, [UI.el("span", { text: (local ? T("Voice.YourScreen") : label + "’s screen") }), full])]);
      videos.set(connectionId, tile);
      stage.appendChild(tile);
    });
    C.on("RemoteVideoEnded", ({ connectionId }) => {
      const tile = videos.get(connectionId);
      if (tile) { tile.remove(); videos.delete(connectionId); }
    });
    renderDock();
  };
})();
