// Used by TimerAlertService: a short chime plus a flashing tab title when a timer finishes.

let audio;
let flashHandle = null;
let flashText = null;
let normalTitle = null;

// message is already in the user's language, e.g. "Time's up: Pomodoro" or "¡Se acabó el tiempo!: Pomodoro".
export function alertTimeUp(message) {
    chime();
    flash(`⏰ ${message}`);
}

function chime() {
    try {
        audio ??= new (window.AudioContext || window.webkitAudioContext)();
        if (audio.state === "suspended") audio.resume();

        const start = audio.currentTime;
        [880, 660, 880].forEach((freq, i) => {
            const t = start + i * 0.35;
            const tone = audio.createOscillator();
            const volume = audio.createGain();
            tone.type = "sine";
            tone.frequency.value = freq;
            volume.gain.setValueAtTime(0.0001, t);
            volume.gain.exponentialRampToValueAtTime(0.3, t + 0.02);
            volume.gain.exponentialRampToValueAtTime(0.0001, t + 0.3);
            tone.connect(volume).connect(audio.destination);
            tone.start(t);
            tone.stop(t + 0.32);
        });
    } catch {
        // Some browsers block sound until the page has been clicked; the visual alert still shows.
    }
}

function flash(text) {
    stopFlash();
    flashText = text;
    normalTitle = document.title;
    let showAlert = true;
    flashHandle = setInterval(() => {
        // Pick up a new page title if the user navigated while flashing.
        if (document.title !== flashText) normalTitle = document.title;
        document.title = showAlert ? flashText : normalTitle;
        showAlert = !showAlert;
    }, 1000);
    document.title = flashText;
}

export function stopFlash() {
    if (flashHandle !== null) {
        clearInterval(flashHandle);
        flashHandle = null;
    }
    if (flashText !== null && document.title === flashText && normalTitle !== null) {
        document.title = normalTitle;
    }
    flashText = null;
}
