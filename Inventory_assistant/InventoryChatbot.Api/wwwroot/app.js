// Generate a session ID for this browser session
let sessionId = sessionStorage.getItem("chatSessionId");
if (!sessionId) {
    sessionId = "session_" + Date.now() + "_" + Math.random().toString(36).substring(2, 15);
    sessionStorage.setItem("chatSessionId", sessionId);
}

// Helper to escape HTML
function escapeHtml(text) {
    const div = document.createElement("div");
    div.textContent = text;
    return div.innerHTML;
}

// Helper to format timestamp
function getTimeString() {
    const now = new Date();
    return now.toLocaleTimeString("en-US", { hour: "2-digit", minute: "2-digit" });
}

// Small helper for async delays (for more natural "thinking")
function sleep(ms) {
    return new Promise((resolve) => setTimeout(resolve, ms));
}

// Helper to update the thinking indicator status text
function updateThinkingStatus(thinkingIndicator, text) {
    if (!thinkingIndicator) return;
    const textEl = thinkingIndicator.querySelector(".thinking-text");
    if (textEl && text) {
        textEl.textContent = text;
    }
}

// Send message to API
async function sendMessage(message) {
    const chat = document.getElementById("chat");

    // Add user message to chat
    const userMsg = document.createElement("div");
    userMsg.className = "msg user";
    userMsg.innerHTML = `
        <div class="content">${escapeHtml(message)}</div>
        <div class="meta">
          <div class="time">${getTimeString()}</div>
          <div>You</div>
        </div>
      `;

    chat.appendChild(userMsg);
    chat.scrollTop = chat.scrollHeight;

    try {
        // Create assistant message with a thinking indicator that will be replaced by the answer.
        const assistantMsg = document.createElement("div");
        assistantMsg.className = "msg assistant";
        assistantMsg.innerHTML = `
          <div class="content">
            <div class="thinking-indicator">
              <div class="spinner"></div>
              <span class="thinking-text">Thinking...</span>
            </div>
            <div class="assistant-answer" style="display:none;"></div>
            <div class="sql-container" style="display:none;"></div>
          </div>
          <div class="meta">
            <div class="time">${getTimeString()}</div>
            <div>Inventory Assistant</div>
            <div class="assistant-meta-extra"></div>
          </div>
        `;
        chat.appendChild(assistantMsg);
        chat.scrollTop = chat.scrollHeight;

        const thinkingIndicator = assistantMsg.querySelector(".thinking-indicator");
        const answerEl = assistantMsg.querySelector(".assistant-answer");
        const sqlContainer = assistantMsg.querySelector(".sql-container");
        const metaExtra = assistantMsg.querySelector(".assistant-meta-extra");

        // Call the streaming API (SSE over fetch)
        const response = await fetch("/api/chat/stream", {
            method: "POST",
            headers: {
                "Content-Type": "application/json",
            },
            body: JSON.stringify({
                session_id: sessionId,
                message: message,
                context: {},
            }),
        });

        if (!response.ok) {
            throw new Error(`HTTP error! status: ${response.status}`);
        }

        const reader = response.body.getReader();
        const decoder = new TextDecoder();
        let buffer = "";

        const startTime = Date.now();
        const minThinkingTime = 10000; // 10 seconds minimum for a "premium" deep-think feel
        const minStepTime = 1200; // 1.2s per step so the user can easily read it
        const fillerSteps = [
            "Analyzing data relationships",
            "Refining search filters",
            "Validating join conditions",
            "Checking data consistency",
            "Recalculating aggregates",
            "Running security checks",
            "Optimizing query performance",
            "Finalizing result set",
        ];
        let fillerIndex = 0;
        let lastStepTime = Date.now();

        async function handleEvent(eventName, payload) {
            if (eventName === "thinking_delta" || eventName === "thinking_step" || eventName === "loading_state") {
                const text = (payload && (payload.delta || payload.step || payload.state)) || "";
                if (text) {
                    // Ensure enough time has passed since the last step for readability
                    const now = Date.now();
                    const elapsedSinceStep = now - lastStepTime;
                    if (elapsedSinceStep < minStepTime) {
                        await sleep(minStepTime - elapsedSinceStep);
                    }
                    updateThinkingStatus(thinkingIndicator, text);
                    lastStepTime = Date.now();
                }
                return;
            }

            if (eventName === "error") {
                const msg = payload && payload.message ? payload.message : "Unknown error";
                if (answerEl) {
                    answerEl.style.color = "var(--error)";
                    answerEl.textContent = `Failed to get response: ${msg}`;
                }
                return;
            }

            if (eventName === "final") {
                const data = payload || {};

                // Complete the thinking session
                while (true) {
                    const now = Date.now();
                    const totalElapsed = now - startTime;
                    const sinceLastStep = now - lastStepTime;

                    if (totalElapsed >= minThinkingTime && sinceLastStep >= minStepTime) {
                        break;
                    }

                    // If we still have time, show filler steps
                    if (sinceLastStep >= minStepTime) {
                        if (fillerIndex < fillerSteps.length) {
                            updateThinkingStatus(thinkingIndicator, fillerSteps[fillerIndex++]);
                            lastStepTime = Date.now();
                        } else {
                            // Just wait if we ran out of fillers
                            await sleep(minStepTime);
                        }
                    } else {
                        await sleep(minStepTime - sinceLastStep);
                    }
                }

                // Fade out and remove the thinking indicator
                if (thinkingIndicator) {
                    thinkingIndicator.classList.add("fade-out");
                    thinkingIndicator.addEventListener("animationend", () => {
                        thinkingIndicator.remove();
                    });
                }

                // Show the answer
                if (answerEl) {
                    answerEl.style.display = "";
                    answerEl.textContent = data.natural_language_answer || "No response";
                }

                // Show SQL if present
                if (sqlContainer) {
                    sqlContainer.innerHTML = "";
                    if (data.sql_query) {
                        sqlContainer.style.display = "";
                        sqlContainer.innerHTML = `<div class="sql">${escapeHtml(data.sql_query)}</div>`;
                    }
                }

                // Meta info
                const metaParts = [];
                if (data.latency_ms) metaParts.push(`${data.latency_ms}ms`);
                if (data.token_usage && data.token_usage.total_tokens) metaParts.push(`${data.token_usage.total_tokens} tokens`);
                if (data.model) metaParts.push(data.model);
                if (metaExtra) metaExtra.innerHTML = metaParts.length ? `- ${escapeHtml(metaParts.join(" - "))}` : "";
            }
        }

        while (true) {
            const { value, done } = await reader.read();
            if (done) break;
            buffer += decoder.decode(value, { stream: true });

            let idx;
            while ((idx = buffer.indexOf("\n\n")) !== -1) {
                const rawEvent = buffer.slice(0, idx);
                buffer = buffer.slice(idx + 2);

                let eventName = "message";
                let dataStr = "";
                const lines = rawEvent.split("\n");
                for (const line of lines) {
                    if (line.startsWith("event:")) eventName = line.slice(6).trim();
                    if (line.startsWith("data:")) dataStr += line.slice(5).trim();
                }
                if (!dataStr) continue;

                let payload;
                try {
                    payload = JSON.parse(dataStr);
                } catch (_) {
                    payload = { raw: dataStr };
                }
                await handleEvent(eventName, payload);
            }
        }
    } catch (error) {
        // Show error message
        const errorMsg = document.createElement("div");
        errorMsg.className = "msg assistant";
        errorMsg.innerHTML = `
          <div class="content">
            <p style="color: var(--error);">Failed to get response</p>
            <p style="color: var(--text-muted); font-size: 0.9rem; margin-top: 0.5rem;">
              ${escapeHtml(error.message || "Please check your connection and try again.")}
            </p>
          </div>
          <div class="meta">
            <div class="time">${getTimeString()}</div>
            <div>System Error</div>
          </div>
        `;
        chat.appendChild(errorMsg);
        chat.scrollTop = chat.scrollHeight;
    }
}

// Chat form submission
document.getElementById("form").addEventListener("submit", function (e) {
    e.preventDefault();
    const input = document.getElementById("input");
    const message = input.value.trim();

    if (!message) return;

    // Clear input immediately
    input.value = "";

    // Send message
    sendMessage(message);
});

// Quick action buttons
document.querySelectorAll(".quick-btn").forEach((btn) => {
    btn.addEventListener("click", function () {
        const text = this.textContent.trim();
        document.getElementById("input").value = text;
        document.getElementById("input").focus();
    });
});

// Voice button events
const micBtn = document.getElementById("mic-btn");
if (micBtn) {
    micBtn.addEventListener("click", toggleRecording);
}

const voiceToggleBtn = document.getElementById("voice-toggle");
if (voiceToggleBtn) {
    voiceToggleBtn.addEventListener("click", function () {
        isVoiceOutputEnabled = !isVoiceOutputEnabled;
        const muteLine = this.querySelector(".mute-line");
        if (isVoiceOutputEnabled) {
            this.classList.add("active");
            if (muteLine) muteLine.style.display = "none";
            this.title = "Voice Output Enabled";
            // Pre-load voices if any
            window.speechSynthesis.getVoices();
        } else {
            this.classList.remove("active");
            if (muteLine) muteLine.style.display = "block";
            this.title = "Voice Output Disabled";
            window.speechSynthesis.cancel(); // stop current speech
        }
    });

    // Initialize voice load
    if (window.speechSynthesis) {
        window.speechSynthesis.getVoices();
        window.speechSynthesis.onvoiceschanged = () => window.speechSynthesis.getVoices();
    }
}

// CSS for typing animation
const style = document.createElement("style");
style.textContent = `
      @keyframes typing {
        0%, 60%, 100% { transform: translateY(0); opacity: 0.5; }
        30% { transform: translateY(-8px); opacity: 1; }
      }
    `;
document.head.appendChild(style);

// Auto-focus input on load
document.getElementById("input").focus();
