/* Voice channels, camera and screen sharing over WebRTC (full mesh). The hub only relays signaling messages. */
(function () {
  "use strict";

  /** Translate a UI key; extra arguments fill {0}, {1}, ... in the string. */
  function T(key) {
    return window.FocusFlowI18n ? window.FocusFlowI18n.t.apply(null, arguments) : key;
  }
  const C = window.Community;
  const peers = new Map();         // remote connectionId -> peer
  const voice = (C.voice = {
    channelId: null, selfId: null, muted: false, deafened: false,
    sharing: false, camera: false, view: "call",
    localStream: null, screenStream: null, cameraStream: null
  });
  /* Remote audio is parked in #cm-audio; body is a safe fallback if the page ever loses it. */
  const audioHost = () => document.getElementById("cm-audio") || document.body;

  const send = (target, kind, payload) => C.hub.invoke("SendVoiceSignal", target, kind, JSON.stringify(payload))
    .then((result) => {
      if (result && result.ok === false) console.warn("Voice signal rejected:", kind, result.error);
      return result;
    })
    .catch((error) => {
      console.warn("Voice signal failed:", kind, error);
      return { ok: false };
    });
  const pushState = () => C.hub.invoke("SetVoiceState", voice.muted || voice.deafened, voice.sharing);

  /* The mesh encodes the screen once per peer, so both the capture and every screen sender are
     capped. An uncapped share starves a home uplink and the peers that never receive a decodable
     frame stay black while the sharer's own preview (the raw capture) looks perfect. */
  const SCREEN_CAPTURE = { frameRate: { max: 15 }, width: { max: 1920 }, height: { max: 1080 } };
  const SCREEN_MAX_BITRATE = 1500000;
  const CAMERA_CAPTURE = { width: { ideal: 1280 }, height: { ideal: 720 }, frameRate: { ideal: 24, max: 30 }, facingMode: "user" };

  /* Which remote stream is a camera and which is a screen share. ontrack can fire before the
     matching signal arrives, so the kind is looked up here and re-applied when the signal lands. */
  const videoKinds = new Map();    // connectionId|streamId -> "camera" | "screen"
  const kindKey = (connectionId, streamId) => connectionId + "|" + streamId;

  function createPeer(remoteId, userId) {
    const pc = new RTCPeerConnection({ iceServers: C.state.config.iceServers.map((s) => ({ urls: s.urls, username: s.username || undefined, credential: s.credential || undefined })) });
    const peer = { pc, userId, polite: voice.selfId < remoteId, makingOffer: false, ignoreOffer: false, screenSenders: [], camSenders: [], videos: new Map() };
    peers.set(remoteId, peer);
    voice.localStream.getTracks().forEach((track) => pc.addTrack(track, voice.localStream));
    if (voice.cameraStream) {
      voice.cameraStream.getTracks().forEach((track) => peer.camSenders.push(pc.addTrack(track, voice.cameraStream)));
      send(remoteId, "video", { streamId: voice.cameraStream.id, kind: "camera" });
    }
    if (voice.screenStream) {
      voice.screenStream.getTracks().forEach((track) => peer.screenSenders.push(pc.addTrack(track, voice.screenStream)));
      send(remoteId, "video", { streamId: voice.screenStream.id, kind: "screen" });
    }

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
        audio.muted = voice.deafened;
        audioHost().appendChild(audio);
        audio.play().catch(() => {});
        addMeter("person:" + remoteId, stream);
      } else {
        registerVideo(remoteId, stream, event.track);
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

  /* A remote video track belongs to a camera or to a screen share; the tile is rebuilt when the
     first frame arrives and dropped again when the sender removes or stops the track. */
  function registerVideo(remoteId, stream, track) {
    const peer = peers.get(remoteId);
    if (!peer) return;
    const participant = (C.state.voice[voice.channelId] || []).find((p) => p.connectionId === remoteId);
    const known = videoKinds.get(kindKey(remoteId, stream.id));
    const kind = known || (participant && participant.isSharingScreen ? "screen" : "camera");
    peer.videos.set(stream.id, { stream, track, kind });
    const drop = () => {
      const current = peer.videos.get(stream.id);
      if (!current || current.stream !== stream) return;
      peer.videos.delete(stream.id);
      C.emit("Call");
    };
    const back = () => {
      if (peer.videos.has(stream.id)) return;
      peer.videos.set(stream.id, { stream, track, kind });
      C.emit("Call");
    };
    track.addEventListener("ended", drop);
    track.addEventListener("mute", drop);
    track.addEventListener("unmute", back);
    stream.addEventListener("removetrack", drop);
    C.emit("Call");
  }

  function closePeer(remoteId) {
    const peer = peers.get(remoteId);
    if (!peer) return;
    peers.delete(remoteId);
    try { peer.pc.close(); } catch { /* already closed */ }
    audioHost().querySelectorAll('[data-peer="' + remoteId + '"]').forEach((node) => node.remove());
    [...videoKinds.keys()].forEach((key) => { if (key.startsWith(remoteId + "|")) videoKinds.delete(key); });
    dropMeter("person:" + remoteId);
    C.emit("Call");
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
      } else if (kind === "video") {
        const key = kindKey(fromConnectionId, payload.streamId);
        if (payload.kind === "off") videoKinds.delete(key); else videoKinds.set(key, payload.kind);
        const known = peer.videos.get(payload.streamId);
        if (known && payload.kind !== "off") { known.kind = payload.kind; }
        if (payload.kind === "off" && known) { peer.videos.delete(payload.streamId); }
        C.emit("Call");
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
    C.emit("Call");
  });

  /* ---------------------------------------------------------------- mic / deafen */
  /** One place decides whether the microphone is live: muted, deafened or neither. */
  function applyMic() {
    const off = voice.muted || voice.deafened;
    if (voice.localStream) voice.localStream.getAudioTracks().forEach((track) => { track.enabled = !off; });
  }

  voice.toggleMute = function () {
    if (!voice.localStream) return;
    voice.muted = !voice.muted;
    applyMic();
    pushState();
    C.emit("VoiceSelf");
    C.emit("Call");
  };

  /** Deafen silences everyone else and mutes the mic, the way Discord's headphone toggle does. */
  voice.toggleDeafen = function () {
    voice.deafened = !voice.deafened;
    audioHost().querySelectorAll("audio").forEach((node) => { node.muted = voice.deafened; });
    applyMic();
    pushState();
    C.emit("VoiceSelf");
    C.emit("Call");
  };

  /* ---------------------------------------------------------------- camera */
  voice.toggleCamera = async function () {
    if (!voice.channelId) return;
    if (voice.camera) { stopCamera(); return; }
    if (!navigator.mediaDevices || !navigator.mediaDevices.getUserMedia) {
      UI.toast(T("Voice.NoCameraSupport"), "error");
      return;
    }
    let stream;
    try {
      stream = await navigator.mediaDevices.getUserMedia({ video: CAMERA_CAPTURE, audio: false });
    } catch (error) {
      UI.toast(T("Voice.NoCamera"), "error");
      return;
    }
    voice.cameraStream = stream;
    voice.camera = true;
    const track = stream.getVideoTracks()[0];
    if (track) {
      track.contentHint = "motion";
      track.addEventListener("ended", () => { if (voice.cameraStream === stream) stopCamera(); });
    }
    peers.forEach((peer, remoteId) => {
      stream.getTracks().forEach((t) => peer.camSenders.push(peer.pc.addTrack(t, stream)));
      send(remoteId, "video", { streamId: stream.id, kind: "camera" });
    });
    addMeter("person:" + voice.selfId, voice.localStream);
    C.emit("VoiceSelf");
    C.emit("Call");
  };

  function stopCamera() {
    if (!voice.cameraStream) return;
    const stream = voice.cameraStream;
    stream.getTracks().forEach((track) => track.stop());
    peers.forEach((peer, remoteId) => {
      peer.camSenders.forEach((sender) => { try { peer.pc.removeTrack(sender); } catch { /* peer closed */ } });
      peer.camSenders = [];
      send(remoteId, "video", { streamId: stream.id, kind: "off" });
    });
    voice.cameraStream = null;
    voice.camera = false;
    C.emit("VoiceSelf");
    C.emit("Call");
  }

  /* ---------------------------------------------------------------- join / leave */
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
    voice.deafened = false;
    voice.view = "call";
    addMeter("person:" + voice.selfId, voice.localStream);
    result.participants.forEach((p) => { if (!peers.has(p.connectionId)) createPeer(p.connectionId, p.userId); });
    C.emit("VoiceSelf");
    C.emit("Call");
  };

  voice.leave = async function (silent) {
    if (!voice.channelId) return;
    if (voice.sharing) stopScreen(true);
    stopCamera();
    [...peers.keys()].forEach(closePeer);
    if (voice.localStream) voice.localStream.getTracks().forEach((t) => t.stop());
    dropMeter("person:" + voice.selfId);
    voice.localStream = null;
    voice.channelId = null;
    voice.muted = false;
    voice.deafened = false;
    voice.view = "call";
    audioHost().querySelectorAll("audio").forEach((node) => { node.muted = false; });
    if (!silent || C.hub.isConnected()) await C.hub.invoke("LeaveVoice");
    C.emit("VoiceSelf");
    C.emit("Call");
  };

  voice.toggle = (channel) => (voice.channelId === channel.channelId ? voice.leave() : voice.join(channel));

  /* ---------------------------------------------------------------- screen share */
  function stopScreen(quiet) {
    if (!voice.screenStream) return;
    const stream = voice.screenStream;
    stream.getTracks().forEach((track) => track.stop());
    peers.forEach((peer, remoteId) => {
      peer.screenSenders.forEach((sender) => { try { peer.pc.removeTrack(sender); } catch { /* peer closed */ } });
      peer.screenSenders = [];
      send(remoteId, "video", { streamId: stream.id, kind: "off" });
    });
    voice.screenStream = null;
    voice.sharing = false;
    if (!quiet) { pushState(); C.emit("VoiceSelf"); }
    C.emit("Call");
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
    const stream = voice.screenStream;
    peers.forEach((peer, remoteId) => {
      stream.getTracks().forEach((track) => peer.screenSenders.push(peer.pc.addTrack(track, stream)));
      capPeerScreen(peer);
      send(remoteId, "video", { streamId: stream.id, kind: "screen" });
    });
    if (screenTrack) screenTrack.addEventListener("ended", () => stopScreen(false));
    pushState();
    C.emit("VoiceSelf");
    C.emit("Call");
  };

  C.on("Reconnected", () => {
    if (voice.channelId) { voice.leave(true); UI.toast(T("Voice.Disconnected"), "error"); }
  });
  window.addEventListener("beforeunload", () => { if (voice.channelId) C.hub.invoke("LeaveVoice"); });

  /* The call view and dock styles live in their own namespaced file (voice-controls.css) so they
     never collide with community.css. It is linked from Teams.cshtml, and also added here when the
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
    cam: '<rect x="2.6" y="6.6" width="12.4" height="10.8" rx="2.6"/><path d="M15 11.3l5.1-3a.75.75 0 0 1 1.15.65v6.1a.75.75 0 0 1-1.15.65L15 12.7z"/>',
    camOff: '<rect x="2.6" y="6.6" width="12.4" height="10.8" rx="2.6"/><path d="M15 11.3l5.1-3a.75.75 0 0 1 1.15.65v6.1a.75.75 0 0 1-1.15.65L15 12.7z"/><path d="M3.4 3.4 20.6 20.6"/>',
    screen: '<rect x="3" y="4.5" width="18" height="12" rx="2.2"/><path d="M9 20h6"/><path d="M12 16.6V20"/>',
    screenOff: '<rect x="3" y="4.5" width="18" height="12" rx="2.2"/><path d="M9 20h6"/><path d="M12 16.6V20"/><path d="M4 3.2 20 21"/>',
    headphones: '<path d="M4 14.5v-2.2a8 8 0 0 1 16 0v2.2"/><rect x="2.6" y="13.4" width="4.4" height="6.6" rx="2.2"/><rect x="17" y="13.4" width="4.4" height="6.6" rx="2.2"/>',
    headphonesOff: '<path d="M4 14.5v-2.2a8 8 0 0 1 16 0v2.2"/><rect x="2.6" y="13.4" width="4.4" height="6.6" rx="2.2"/><rect x="17" y="13.4" width="4.4" height="6.6" rx="2.2"/><path d="M4 3.4 20 20.6"/>',
    hangup: '<path d="M4.7 14.4c4.1-3.4 10.5-3.4 14.6 0l1.2-1.9c.5-.8.3-1.9-.5-2.4A15.2 15.2 0 0 0 12 7.6c-3.1 0-6.1 1-8 2.5-.8.6-1 1.6-.5 2.4z"/><path d="M9.6 13.2 8.9 17"/><path d="M14.4 13.2 15.1 17"/>',
    expand: '<path d="M9 3.5H3.5V9"/><path d="M15 3.5h5.5V9"/><path d="M15 20.5h5.5V15"/><path d="M9 20.5H3.5V15"/>',
    collapse: '<path d="M3.5 9H9V3.5"/><path d="M20.5 9H15V3.5"/><path d="M20.5 15H15v5.5"/><path d="M3.5 15H9v5.5"/>'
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

  /* ---- call view ---- */
  const tiles = new Map();         // tile key -> { root, video, fallback, nameEl, flags, kind }
  let stage = null;
  let grid = null;
  let main = null;
  let dock = null;
  let mobileBar = null;

  /* ---- speaking meter: a green ring on the tile of whoever is talking ---- */
  let audioCtx = null;
  const meters = new Map();        // tile key -> { analyser, data }

  function addMeter(key, stream) {
    if (!stream || !stream.getAudioTracks || !stream.getAudioTracks().length) return;
    if (meters.has(key)) return;
    try {
      if (!audioCtx) audioCtx = new (window.AudioContext || window.webkitAudioContext)();
      if (audioCtx.state === "suspended") audioCtx.resume().catch(() => {});
      const analyser = audioCtx.createAnalyser();
      analyser.fftSize = 512;
      audioCtx.createMediaStreamSource(stream).connect(analyser);
      meters.set(key, { analyser, data: new Uint8Array(analyser.fftSize) });
    } catch (error) { console.warn("Speaking meter unavailable", error); }
  }

  function dropMeter(key) { meters.delete(key); }

  window.setInterval(() => {
    if (!voice.channelId || !meters.size) return;
    meters.forEach((meter, key) => {
      const tile = tiles.get(key);
      if (!tile) return;
      try {
        meter.analyser.getByteTimeDomainData(meter.data);
        let sum = 0;
        for (let i = 0; i < meter.data.length; i += 1) { const v = (meter.data[i] - 128) / 128; sum += v * v; }
        tile.root.classList.toggle("is-speaking", Math.sqrt(sum / meter.data.length) > 0.022);
      } catch { /* analyser went away with the track */ }
    });
  }, 220);

  /** Deterministic tile tint, so the same person keeps the same colour like a Discord placeholder. */
  function tint(userId) {
    const text = String(userId || "0");
    let hash = 0;
    for (let i = 0; i < text.length; i += 1) hash = (hash * 31 + text.charCodeAt(i)) % 360;
    return hash;
  }

  function callPeople() {
    return C.state.voice[voice.channelId] || [];
  }

  /** Tiles in order: screen shares first, then one tile per participant. */
  function callItems() {
    const items = [];
    callPeople().forEach((person) => {
      const self = person.connectionId === voice.selfId;
      if (self) {
        if (voice.screenStream) items.push({ key: "screen:" + person.connectionId, kind: "screen", stream: voice.screenStream, person, self: true });
      } else {
        const peer = peers.get(person.connectionId);
        if (peer) {
          peer.videos.forEach((video) => {
            if (video.kind === "screen") items.push({ key: "screen:" + person.connectionId + ":" + video.stream.id, kind: "screen", stream: video.stream, person, self: false });
          });
        }
      }
      const peer = peers.get(person.connectionId);
      let camera = null;
      if (self) camera = voice.cameraStream;
      else if (peer) { const found = [...peer.videos.values()].find((video) => video.kind === "camera"); camera = found ? found.stream : null; }
      items.push({ key: "person:" + person.connectionId, kind: "camera", stream: camera, person, self });
    });
    return items;
  }

  function createTile(item) {
    const video = UI.el("video", { autoplay: true, playsinline: true, muted: true, class: "ffc-video" });
    video.muted = true;   // your own camera and every remote tile play through #cm-audio, never twice
    const avatar = UI.el("div", { class: "ffc-avatar" }, [UI.avatarElement({ userId: item.person.userId, name: item.person.name }, "ffc-avatar-img")]);
    const hint = UI.el("button", { type: "button", class: "ffc-cam-cta" });
    const fallback = UI.el("div", { class: "ffc-fallback" }, [avatar, hint]);
    const nameEl = UI.el("span", { class: "ffc-name-text" });
    const flags = UI.el("div", { class: "ffc-flags" });
    const watch = UI.el("button", { type: "button", class: "ffc-watch" }, [svgIcon("expand"), UI.el("span", { text: T("Voice.Watch") })]);
    watch.addEventListener("click", (event) => {
      event.stopPropagation();
      if (video.requestFullscreen) video.requestFullscreen().catch(() => {});
    });
    const root = UI.el("div", { class: "ffc-tile", dataset: { kind: item.kind } }, [
      video, fallback,
      UI.el("div", { class: "ffc-label" }, [nameEl, flags]),
      watch
    ]);
    root.style.setProperty("--ffc-h", String(tint(item.person.userId)));
    hint.addEventListener("click", (event) => { event.stopPropagation(); if (item.self) voice.toggleCamera(); });
    return { root, video, fallback, nameEl, flags, hint, watch, kind: item.kind, self: item.self };
  }

  function updateTile(tile, item) {
    const person = item.person;
    const hasStream = !!item.stream;
    if (tile.kind !== item.kind) { tile.kind = item.kind; tile.root.dataset.kind = item.kind; }
    if (item.stream && tile.video.srcObject !== item.stream) {
      tile.video.srcObject = item.stream;
      tile.video.play().catch(() => {});
    } else if (!item.stream && tile.video.srcObject) {
      tile.video.srcObject = null;
    }
    tile.root.classList.toggle("has-video", hasStream);
    tile.root.classList.toggle("is-self", item.self);
    tile.nameEl.textContent = person.name + (item.self ? " (" + T("Voice.You") + ")" : "");

    // The camera hint only makes sense on your own empty tile, like Discord's "Turn On Camera".
    const showHint = item.self && item.kind === "camera" && !hasStream;
    tile.hint.hidden = !showHint;
    if (showHint) {
      UI.clear(tile.hint);
      tile.hint.append(svgIcon("cam"), UI.el("span", { text: T("Voice.TurnOnCamera") }));
    }

    UI.clear(tile.flags);
    if (item.kind === "camera") {
      const muted = item.self ? (voice.muted || voice.deafened) : person.isMuted;
      if (muted) tile.flags.appendChild(UI.el("span", { class: "ffc-flag is-muted", title: T("Voice.Muted") }, [svgIcon("micOff")]));
      const camOff = item.self ? !voice.camera : !hasStream;
      if (camOff) tile.flags.appendChild(UI.el("span", { class: "ffc-flag", title: T("Voice.CameraOff") }, [svgIcon("camOff")]));
    }
    tile.watch.hidden = item.kind !== "screen";
  }

  /** Tile sizes are computed so the grid fills the stage like Discord's: equal 16:9 tiles, centred.
      The column count follows Discord's table for the number of people, then drops if the window
      is too narrow to keep a tile readable. */
  function layoutGrid() {
    if (!grid) return;
    const count = grid.children.length;
    if (!count) return;
    const width = grid.clientWidth - 20;
    const height = grid.clientHeight - 20;
    if (width <= 0 || height <= 0) return;
    const gap = 8;
    const preferred = count <= 1 ? 1 : count <= 2 ? 2 : count <= 4 ? 2 : count <= 9 ? 3 : 4;
    let cols = Math.min(preferred, count);
    while (cols > 1 && (width - gap * (cols - 1)) / cols < 190) cols -= 1;
    const rows = Math.ceil(count / cols);
    const cellWidth = (width - gap * (cols - 1)) / cols;
    const cellHeight = (height - gap * (rows - 1)) / rows;
    const tileWidth = Math.min(cellWidth, cellHeight * 16 / 9);
    const tileHeight = tileWidth * 9 / 16;
    if (tileWidth <= 0) return;
    grid.style.gridTemplateColumns = "repeat(" + cols + ", " + Math.round(tileWidth) + "px)";
    grid.style.gridAutoRows = Math.round(tileHeight) + "px";
    // An incomplete last row sits in the middle, the way Discord centres it.
    const lastRow = count - (rows - 1) * cols;
    const offset = Math.floor((cols - lastRow) / 2);
    Array.from(grid.children).forEach((tile, index) => {
      const inLastRow = index >= (rows - 1) * cols;
      if (inLastRow && lastRow < cols) {
        tile.style.gridRowStart = String(rows);
        tile.style.gridColumnStart = String(offset + (index - (rows - 1) * cols) + 1);
      } else {
        tile.style.gridRowStart = "";
        tile.style.gridColumnStart = "";
      }
    });
  }

  function renderCall() {
    if (!stage || !grid) return;
    const open = !!voice.channelId && voice.view === "call";
    stage.hidden = !open;
    if (main) main.classList.toggle("ffc-open", open);
    if (!open) {
      tiles.forEach((tile) => tile.root.remove());
      tiles.clear();
      return;
    }
    const channel = C.channel(voice.channelId);
    const items = callItems();
    const seen = new Set();
    items.forEach((item, index) => {
      let tile = tiles.get(item.key);
      if (!tile) { tile = createTile(item); tiles.set(item.key, tile); }
      updateTile(tile, item);
      seen.add(item.key);
      if (grid.children[index] !== tile.root) grid.insertBefore(tile.root, grid.children[index] || null);
    });
    [...tiles.keys()].forEach((key) => {
      if (seen.has(key)) return;
      tiles.get(key).root.remove();
      tiles.delete(key);
    });
    if (titleEl) titleEl.textContent = channel ? channel.name : "";
    if (countEl) countEl.textContent = T("Voice.InCall", items.filter((item) => item.kind === "camera").length);
    renderBar();
    layoutGrid();
  }

  let titleEl = null;
  let countEl = null;
  let barButtons = null;

  function controlButton(name, label, onClick, className) {
    const button = UI.el("button", {
      type: "button",
      class: "ffc-btn" + (className ? " " + className : ""),
      title: label,
      "aria-label": label
    }, [svgIcon(name)]);
    button.addEventListener("click", onClick);
    return button;
  }

  /** The bottom bar is built once; renderBar only flips its state classes. */
  function buildBar() {
    const bar = UI.el("div", { class: "ffc-bar" });
    const mic = controlButton("mic", T("Voice.Mute"), () => voice.toggleMute());
    const deafen = controlButton("headphones", T("Voice.Deafen"), () => voice.toggleDeafen());
    const camera = controlButton("cam", T("Voice.Camera"), () => voice.toggleCamera());
    const screen = controlButton("screen", T("Voice.ShareScreen"), () => voice.toggleScreen());
    const leave = controlButton("hangup", T("Voice.Leave"), () => voice.leave(), "is-leave");
    bar.append(mic, deafen, camera, screen, leave);
    barButtons = { mic, deafen, camera, screen, leave };
    return bar;
  }

  function renderBar() {
    if (!barButtons) return;
    const muted = voice.muted || voice.deafened;
    barButtons.mic.classList.toggle("is-off", muted);
    barButtons.mic.setAttribute("aria-pressed", String(voice.muted));
    barButtons.mic.title = iconLabel(voice.muted ? "Voice.Unmute" : "Voice.Mute");
    barButtons.mic.replaceChildren(svgIcon(voice.muted ? "micOff" : "mic"));
    barButtons.deafen.classList.toggle("is-off", voice.deafened);
    barButtons.deafen.setAttribute("aria-pressed", String(voice.deafened));
    barButtons.deafen.title = iconLabel(voice.deafened ? "Voice.Undeafen" : "Voice.Deafen");
    barButtons.deafen.replaceChildren(svgIcon(voice.deafened ? "headphonesOff" : "headphones"));
    barButtons.camera.classList.toggle("is-on", voice.camera);
    barButtons.camera.setAttribute("aria-pressed", String(voice.camera));
    barButtons.camera.title = iconLabel(voice.camera ? "Voice.StopCamera" : "Voice.Camera");
    barButtons.camera.replaceChildren(svgIcon(voice.camera ? "cam" : "camOff"));
    barButtons.screen.classList.toggle("is-on", voice.sharing);
    barButtons.screen.setAttribute("aria-pressed", String(voice.sharing));
    barButtons.screen.title = iconLabel(voice.sharing ? "Voice.StopShare" : "Voice.ShareScreen");
    barButtons.screen.replaceChildren(svgIcon(voice.sharing ? "screenOff" : "screen"));
  }

  function buildStage() {
    titleEl = UI.el("b", { class: "ffc-title" });
    countEl = UI.el("span", { class: "ffc-count" });
    const toChat = UI.el("button", { type: "button", class: "ffc-head-btn", title: T("Voice.ShowChat"), "aria-label": T("Voice.ShowChat") }, [svgIcon("collapse")]);
    toChat.addEventListener("click", () => { voice.view = "chat"; renderCall(); renderDock(); });
    grid = UI.el("div", { class: "ffc-grid" });
    stage.append(
      UI.el("div", { class: "ffc-head" }, [
        UI.el("span", { class: "ffc-live", "aria-hidden": "true" }),
        UI.el("span", { class: "ffc-head-main" }, [titleEl, countEl]),
        toChat
      ]),
      grid,
      buildBar()
    );
    if (window.ResizeObserver) new ResizeObserver(() => layoutGrid()).observe(grid);
    else window.addEventListener("resize", layoutGrid);
  }

  /* ---- sidebar dock: who is connected, plus the quick controls ---- */
  function renderDock() {
    if (!dock) return;
    UI.clear(dock);
    dock.hidden = !voice.channelId;
    if (!voice.channelId) { renderMobileBar(); return; }
    const channel = C.channel(voice.channelId);
    const name = channel ? channel.name : "";
    const people = callPeople();

    const head = UI.el("button", { type: "button", class: "ffv-head", title: T("Voice.OpenCall"), "aria-label": T("Voice.OpenCall") }, [
      UI.el("span", { class: "ffv-live", "aria-hidden": "true" }),
      UI.el("span", { class: "ffv-chan-name", text: name }),
      UI.el("span", { class: "ffv-count", text: String(people.length) })
    ]);
    head.addEventListener("click", () => { voice.view = "call"; renderCall(); });

    const status = UI.el("div", { class: "ffv-status", role: "status", "aria-live": "polite" });
    if (voice.muted || voice.deafened) status.appendChild(UI.el("span", { class: "ffv-chip is-muted" }, [svgIcon("micOff"), UI.el("span", { text: T("Voice.Muted") })]));
    if (voice.camera) status.appendChild(UI.el("span", { class: "ffv-chip is-camera" }, [svgIcon("cam"), UI.el("span", { text: T("Voice.CameraOn") })]));
    if (voice.sharing) status.appendChild(UI.el("span", { class: "ffv-chip is-sharing" }, [svgIcon("screen"), UI.el("span", { text: T("Voice.SharingScreen") })]));

    const iconButton = (name, label, onClick, active) => {
      const button = UI.el("button", {
        type: "button",
        class: "ffv-icon-btn" + (active ? " is-on" : ""),
        title: label,
        "aria-label": label,
        "aria-pressed": String(!!active)
      }, [svgIcon(name)]);
      button.addEventListener("click", onClick);
      return button;
    };

    const row = UI.el("div", { class: "ffv-actions" }, [
      iconButton(voice.muted || voice.deafened ? "micOff" : "mic", iconLabel(voice.muted ? "Voice.Unmute" : "Voice.Mute"), () => voice.toggleMute(), voice.muted),
      iconButton(voice.camera ? "cam" : "camOff", iconLabel(voice.camera ? "Voice.StopCamera" : "Voice.Camera"), () => voice.toggleCamera(), voice.camera),
      iconButton(voice.sharing ? "screenOff" : "screen", iconLabel(voice.sharing ? "Voice.StopShare" : "Voice.ShareScreen"), () => voice.toggleScreen(), voice.sharing),
      iconButton("hangup", iconLabel("Voice.Leave"), () => voice.leave(), false)
    ]);
    row.lastChild.classList.add("is-leave");

    dock.appendChild(UI.el("div", { class: "ffv" }, [head, status, row]));
    renderMobileBar();
  }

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
      class: "m-voicebar-btn" + (voice.muted || voice.deafened ? " is-muted" : ""),
      title: muteLabel,
      "aria-label": muteLabel,
      "aria-pressed": voice.muted ? "true" : "false"
    }, [svgIcon(voice.muted || voice.deafened ? "micOff" : "mic")]);
    mute.addEventListener("click", voice.toggleMute);
    const camLabel = iconLabel(voice.camera ? "Voice.StopCamera" : "Voice.Camera");
    const cam = UI.el("button", { type: "button", class: "m-voicebar-btn" + (voice.camera ? " is-on" : ""), title: camLabel, "aria-label": camLabel }, [svgIcon(voice.camera ? "cam" : "camOff")]);
    cam.addEventListener("click", () => voice.toggleCamera());
    const openLabel = iconLabel("Voice.OpenCall");
    const open = UI.el("button", { type: "button", class: "m-voicebar-btn", title: openLabel, "aria-label": openLabel }, [svgIcon("expand")]);
    open.addEventListener("click", () => { voice.view = "call"; renderCall(); });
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
      cam,
      open,
      leave
    );
    mobileBar.classList.add("show");
  }

  C.mountVoiceUi = function () {
    dock = document.getElementById("cm-voice-dock");
    stage = document.getElementById("cm-stage");
    main = stage ? stage.closest(".cm-main") : null;
    if (stage) { stage.classList.add("ff-call"); buildStage(); }
    C.on("VoiceSelf", () => { renderDock(); renderCall(); });
    C.on("Call", renderCall);
    C.on("Voice", () => { renderDock(); renderCall(); });
    window.addEventListener("resize", () => { layoutGrid(); renderMobileBar(); });
    // Opening a text channel collapses the call to the sidebar dock, the way Discord does.
    if (typeof C.selectChannel === "function") {
      const openChannel = C.selectChannel;
      C.selectChannel = function () {
        const result = openChannel.apply(C, arguments);
        if (voice.channelId) { voice.view = "chat"; renderCall(); renderDock(); }
        return result;
      };
    }
    renderDock();
    renderCall();
  };
})();
