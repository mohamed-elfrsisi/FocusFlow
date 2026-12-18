/* SignalR connection to /hubs/community. Turns server pushes into Community events. */
(function () {
  "use strict";

  /** Translate a UI key; extra arguments fill {0}, {1}, ... in the string. */
  function T(key) {
    return window.FocusFlowI18n ? window.FocusFlowI18n.t.apply(null, arguments) : key;
  }
  const C = window.Community;
  const EVENTS = ["LayoutChanged", "MessageCreated", "MessageUpdated", "MessageDeleted", "ReactionsChanged", "ThreadChanged",
    "MemberMuteChanged", "FriendsChanged", "DirectMessageReceived", "DirectMessageUpdated", "DirectMessagesRead", "DirectMessagesChanged",
    "PresenceChanged", "Typing", "VoiceStateChanged", "VoiceSignal"];

  const hub = (C.hub = {
    connection: null,
    async start() {
      if (typeof signalR === "undefined") return false;
      hub.connection = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/community")
        .withAutomaticReconnect([0, 1000, 3000, 8000, 15000])
        .build();
      EVENTS.forEach((name) => hub.connection.on(name, (payload) => C.emit(name, payload)));
      hub.connection.onreconnecting(() => C.emit("ConnectionState", "reconnecting"));
      hub.connection.onreconnected(async () => {
        if (C.state.teamId) await hub.invoke("JoinTeamSpace", C.state.teamId).catch(() => {});
        C.emit("ConnectionState", "connected");
        C.emit("Reconnected");
      });
      hub.connection.onclose(() => C.emit("ConnectionState", "closed"));
      try {
        await hub.connection.start();
        if (C.state.teamId) await hub.invoke("JoinTeamSpace", C.state.teamId);
        C.emit("ConnectionState", "connected");
        return true;
      } catch {
        C.emit("ConnectionState", "closed");
        return false;
      }
    },
    isConnected() {
      return !!hub.connection && hub.connection.state === signalR.HubConnectionState.Connected;
    },
    /** Hub methods return { ok, error } objects instead of throwing. */
    async invoke(method, ...args) {
      if (!hub.isConnected()) return { ok: false, error: "Not connected to the live server." };
      const result = await hub.connection.invoke(method, ...args);
      return result || { ok: true };
    }
  });
})();
