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

  const send = (target, kind, payload) => C.hub.invoke("SendVoiceSignal", target, kind, JSON.stringify(payload));
  const pushState = () => C.hub.invoke("SetVoiceState", voice.muted, voice.sharing);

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
      if (["failed", "closed"].includes(pc.connectionState)) closePeer(remoteId);
    };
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
      voice.screenStream = await navigator.mediaDevices.getDisplayMedia({ video: { frameRate: 15 }, audio: false });
    } catch { return; /* the user cancelled the picker */ }
    voice.sharing = true;
    peers.forEach((peer) => voice.screenStream.getTracks().forEach((track) => peer.screenSenders.push(peer.pc.addTrack(track, voice.screenStream))));
    voice.screenStream.getVideoTracks()[0].addEventListener("ended", () => stopScreen(false));
    C.emit("RemoteVideo", { connectionId: "self", userId: C.me().userId, stream: voice.screenStream, local: true });
    pushState();
    C.emit("VoiceSelf");
  };

  C.on("Reconnected", () => {
    if (voice.channelId) { voice.leave(true); UI.toast(T("Voice.Disconnected"), "error"); }
  });
  window.addEventListener("beforeunload", () => { if (voice.channelId) C.hub.invoke("LeaveVoice"); });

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
      const mute = UI.el("button", {
        type: "button",
        class: "m-voicebar-btn" + (voice.muted ? " danger" : ""),
        text: voice.muted ? "🔇" : "🎙",
        title: voice.muted ? "Unmute" : "Mute",
        "aria-label": voice.muted ? "Unmute" : "Mute"
      });
      mute.addEventListener("click", voice.toggleMute);
      const leave = UI.el("button", { type: "button", class: "m-voicebar-btn danger", text: "☎", title: "Leave voice", "aria-label": "Leave voice" });
      leave.addEventListener("click", () => voice.leave());
      const count = (C.state.voice[voice.channelId] || []).length;
      mobileBar.append(
        UI.el("div", { class: "m-voicebar-main" }, [
          UI.el("div", { class: "m-voicebar-title", text: "Voice · " + (channel ? channel.name : "") }),
          UI.el("div", { class: "m-voicebar-sub", text: count + (count === 1 ? " person connected" : " people connected") + (voice.muted ? " · muted" : "") })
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
      const mute = UI.el("button", { type: "button", class: "btn btn-sm" + (voice.muted ? " btn-danger" : ""), text: voice.muted ? T("Voice.Unmute") : T("Voice.Mute") });
      mute.addEventListener("click", voice.toggleMute);
      const share = UI.el("button", { type: "button", class: "btn btn-sm" + (voice.sharing ? " btn-primary" : ""), text: voice.sharing ? T("Voice.StopShare") : T("Voice.ShareScreen") });
      share.addEventListener("click", voice.toggleScreen);
      const leave = UI.el("button", { type: "button", class: "btn btn-sm btn-danger", text: T("Voice.Leave") });
      leave.addEventListener("click", () => voice.leave());
      dock.append(UI.el("div", { class: "cm-dock-title" }, [UI.el("span", { class: "cm-live-dot" }), UI.el("span", { text: "Voice connected · " + (channel ? channel.name : "") })]), UI.el("div", { class: "cm-dock-actions" }, [mute, share, leave]));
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
