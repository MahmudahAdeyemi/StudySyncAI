const BASE_URL = "http://localhost:5073";

// ─── User Identity ───
const userId = localStorage.getItem("userId") || crypto.randomUUID();
localStorage.setItem("userId", userId);

let userName = localStorage.getItem("userName") || "";
if (userName) {
  document.getElementById("nameInput").value = userName;
  updateName(userName);
}

function updateName(val) {
  userName = val.trim();
  localStorage.setItem("userName", userName);
  const display = document.getElementById("displayName");
  const avatar = document.getElementById("userAvatar");
  if (userName) {
    display.textContent = userName;
    avatar.textContent = userName.charAt(0).toUpperCase();
  } else {
    display.textContent = "Anonymous";
    avatar.textContent = "?";
  }
}

// ─── On Page Load ───
window.addEventListener("load", async () => {
  await loadUser();
  await loadConversations();
  await loadProgress();
  await loadStudyPlan();
  await loadExams();
});

async function loadUser() {
  try {
    const res = await fetch(`${BASE_URL}/api/user/${userId}?name=${encodeURIComponent(userName)}`);
    if (!res.ok) return;
    const user = await res.json();
    if (user.name && user.name !== "Anonymous") {
      updateName(user.name);
      document.getElementById("nameInput").value = user.name;
    }
    if (user.isReturning) showSystemMessage(`Welcome back, ${user.name || "there"} 👋`);
  } catch { /* fail silently */ }
}

async function loadConversations() {
  try {
    const res = await fetch(`${BASE_URL}/api/conversation/${userId}`);
    if (!res.ok) return;
    const convos = await res.json();
    if (!convos.length) return;
    const chat = document.getElementById("chat");
    chat.innerHTML = "";
    document.getElementById("suggestions").style.display = "none";
    convos.forEach(c => addMessage(c.role === "user" ? "user" : "ai", c.message, false));
  } catch { /* fail silently */ }
}

async function loadStudyPlan() {
  try {
    const res = await fetch(`${BASE_URL}/api/studyplan/${userId}`);
    if (!res.ok) return;
    const plan = await res.json();
    if (!plan?.planJson) return;
    const parsed = JSON.parse(plan.planJson);
    if (parsed?.plan) renderPlan(parsed.plan, new Date(plan.createdAt), true);
  } catch { /* fail silently */ }
}

async function loadExams() {
  try {
    const res = await fetch(`${BASE_URL}/api/exam/${userId}`);
    if (!res.ok) return;
    const exams = await res.json();
    renderExams(exams);
  } catch { /* fail silently */ }
}

// ─── Tab Switching ───
function switchTab(tab) {
  ["chat", "plan", "exams"].forEach(t => {
    document.getElementById(t + "Tab").classList.toggle("active", t === tab);
    document.getElementById(t + "Tab").classList.toggle("hidden", t !== tab);
  });
  document.querySelectorAll(".nav-btn").forEach((btn, i) => {
    btn.classList.toggle("active", ["chat", "plan", "exams"][i] === tab);
  });
}

// ─── Textarea helpers ───
function autoResize(el) {
  el.style.height = "auto";
  el.style.height = Math.min(el.scrollHeight, 120) + "px";
}

function handleKey(e) {
  if (e.key === "Enter" && !e.shiftKey) {
    e.preventDefault();
    sendMessage();
  }
}

function fillSuggestion(el) {
  const input = document.getElementById("messageInput");
  input.value = el.textContent;
  autoResize(input);
  input.focus();
  document.getElementById("suggestions").style.display = "none";
}

// ─── Messages ───
function addMessage(type, text, animate = true) {
  const chat = document.getElementById("chat");
  if (type === "user") document.getElementById("suggestions").style.display = "none";

  const group = document.createElement("div");
  group.classList.add("msg-group", type === "user" ? "user-group" : "ai-group");
  if (!animate) group.style.animation = "none";

  if (type !== "user") {
    const avatar = document.createElement("div");
    avatar.classList.add("msg-avatar");
    avatar.textContent = type === "system" ? "✦" : "AI";
    group.appendChild(avatar);
  }

  const bubble = document.createElement("div");
  bubble.classList.add("msg-bubble", type === "user" ? "user-bubble" : "ai-bubble");
  if (type === "system") {
    bubble.style.cssText = "background:transparent;border:none;font-size:13px;color:var(--text3);padding:4px 0;";
  }
  bubble.innerHTML = formatText(text);
  group.appendChild(bubble);
  chat.appendChild(group);
  chat.scrollTop = chat.scrollHeight;
}

function showSystemMessage(text) { addMessage("system", text); }

function formatText(text) {
  const jsonStart = text.indexOf("{");
  const jsonEnd = text.lastIndexOf("}");
  let display = text;
  if (jsonStart !== -1 && jsonEnd !== -1) {
    display = (text.substring(0, jsonStart) + text.substring(jsonEnd + 1)).trim();
  }
  return display
    .replace(/\*\*(.*?)\*\*/g, "<strong>$1</strong>")
    .replace(/\*(.*?)\*/g, "<em>$1</em>")
    .replace(/\n\n/g, "</p><p style='margin-top:8px'>")
    .replace(/\n/g, "<br>");
}

// ─── Typing Indicator ───
function showTyping() {
  const chat = document.getElementById("chat");
  const group = document.createElement("div");
  group.classList.add("msg-group", "ai-group");
  group.id = "typingGroup";
  const avatar = document.createElement("div");
  avatar.classList.add("msg-avatar");
  avatar.textContent = "AI";
  group.appendChild(avatar);
  const bubble = document.createElement("div");
  bubble.classList.add("msg-bubble", "ai-bubble");
  bubble.innerHTML = `<div class="typing-dots"><span></span><span></span><span></span></div>`;
  group.appendChild(bubble);
  chat.appendChild(group);
  chat.scrollTop = chat.scrollHeight;
}

function hideTyping() { document.getElementById("typingGroup")?.remove(); }

// ─── Send Message ───
async function sendMessage() {
  const input = document.getElementById("messageInput");
  const message = input.value.trim();
  if (!message) return;

  const sendBtn = document.getElementById("sendBtn");
  sendBtn.disabled = true;
  input.value = "";
  input.style.height = "auto";

  addMessage("user", message);
  showTyping();

  try {
    const res = await fetch(`${BASE_URL}/api/assistant`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ userId, message, name: userName })
    });

    if (!res.ok) throw new Error("Server error " + res.status);
    const data = await res.json();
    const reply = data.message || data.data || data.reply || "I couldn't respond right now.";

    hideTyping();
    addMessage("ai", reply);
    extractAndRenderPlan(reply);
    await loadExams();

  } catch (err) {
    hideTyping();
    addMessage("ai", `⚠️ Could not reach the server at \`${BASE_URL}\`. Make sure your backend is running.`);
    console.error(err);
  } finally {
    sendBtn.disabled = false;
    input.focus();
  }
}

// ─── Study Plan Extraction ───
function extractAndRenderPlan(text) {
  try {
    const s = text.indexOf("{"), e = text.lastIndexOf("}");
    if (s === -1) return;
    const parsed = JSON.parse(text.substring(s, e + 1));
    if (parsed?.plan?.length) renderPlan(parsed.plan, new Date());
  } catch { /* not a plan */ }
}

// ─── Progress ───
let progressMap = {};

async function loadProgress() {
  try {
    const res = await fetch(`${BASE_URL}/api/planprogress/${userId}`);
    if (!res.ok) return;
    const data = await res.json();
    progressMap = {};
    data.forEach(p => {
      progressMap[progressKey(p.planDay, p.courseName)] = p.isDone;
    });
  } catch { /* fail silently */ }
}

function progressKey(day, course) {
  return `${day}||${course}`;
}

async function markProgress(planDay, courseName, isDone) {
  try {
    await fetch(`${BASE_URL}/api/planprogress/mark`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ userId, planDay, courseName, isDone })
    });
    progressMap[progressKey(planDay, courseName)] = isDone;
    updateProgressBar();
  } catch (err) { console.error("markProgress failed", err); }
}

function updateProgressBar() {
  const rows = document.querySelectorAll(".plan-row[data-day]");
  const total = rows.length;
  const done = Object.values(progressMap).filter(Boolean).length;
  const pct = total === 0 ? 0 : Math.round((done / total) * 100);

  const bar = document.getElementById("progressFill");
  const label = document.getElementById("progressLabel");
  if (bar) bar.style.width = pct + "%";
  if (label) label.textContent = `${done}/${total} sessions completed`;
}

// ─── Render Plan ───
function renderPlan(plan, date = new Date(), silent = false) {
  document.getElementById("planEmpty").classList.add("hidden");
  document.getElementById("planContent").classList.remove("hidden");

  const dateLabel = date.toLocaleDateString("en-GB", { day: "numeric", month: "long", year: "numeric" });
  document.getElementById("planMeta").textContent = `Generated ${dateLabel} · ${plan.length} sessions`;

  const grid = document.getElementById("planGrid");
  grid.innerHTML = `
    <div class="plan-row header">
      <span>Day</span><span>Course</span><span>Task</span><span style="text-align:right">Duration</span><span></span>
    </div>
  `;

  plan.forEach((item, i) => {
    const key = progressKey(item.day, item.course);
    const isDone = progressMap[key] || false;

    const row = document.createElement("div");
    row.classList.add("plan-row");
    if (isDone) row.classList.add("plan-row-done");
    row.dataset.day = item.day || "";
    row.dataset.course = item.course || "";
    row.style.animationDelay = (i * 0.04) + "s";
    row.innerHTML = `
      <div class="plan-day">${item.day || "—"}</div>
      <div><span class="plan-course">${item.course || "—"}</span></div>
      <div class="plan-task">${item.task || "—"}</div>
      <div class="plan-duration">${item.duration || "—"}</div>
      <div class="plan-actions">
        ${isDone
          ? `<span class="done-badge">✅ Done</span>`
          : `<button class="quiz-btn" onclick="openQuizSetup('${esc(item.day)}','${esc(item.course)}','${esc(item.task)}')">Take Quiz</button>`
        }
      </div>
    `;
    grid.appendChild(row);
  });

  updateProgressBar();

  if (!silent) {
    const nudge = document.createElement("div");
    nudge.classList.add("msg-group", "ai-group");
    nudge.innerHTML = `
      <div class="msg-avatar">AI</div>
      <div class="msg-bubble ai-bubble" style="font-size:13px;color:var(--text2)">
        ✅ Study plan saved! Switch to the <strong>Study Plan</strong> tab to see your schedule.
      </div>
    `;
    const chat = document.getElementById("chat");
    chat.appendChild(nudge);
    chat.scrollTop = chat.scrollHeight;
  }
}

// Safe escape for inline onclick attrs
function esc(str) {
  // Escapes for use inside onclick="fn('...')": JS string first, then HTML attribute
  return escHtml((str || "").replace(/\\/g, "\\\\").replace(/'/g, "\\'"));
}

// Escapes text before inserting it as HTML (AI output can contain <, >, & e.g. code)
function escHtml(str) {
  return String(str ?? "")
    .replace(/&/g, "&amp;")
    .replace(/</g, "&lt;")
    .replace(/>/g, "&gt;")
    .replace(/"/g, "&quot;");
}

// ─── Exams ───
function renderExams(exams) {
  const empty = document.getElementById("examsEmpty");
  const content = document.getElementById("examsContent");
  const list = document.getElementById("examsList");

  if (!exams?.length) {
    empty.classList.remove("hidden");
    content.classList.add("hidden");
    return;
  }

  empty.classList.add("hidden");
  content.classList.remove("hidden");

  const sorted = [...exams].sort((a, b) => new Date(a.examDate) - new Date(b.examDate));

  list.innerHTML = sorted.map(exam => {
    const days = exam.daysUntilExam ?? Math.round((new Date(exam.examDate) - new Date()) / 86400000);
    const dateLabel = new Date(exam.examDate).toLocaleDateString("en-GB", {
      weekday: "short", day: "numeric", month: "long"
    });

    let urgencyClass = "urgency-low", urgencyLabel = `${days}d away`, dotStyle = "";
    if (days < 0)        { urgencyClass = "urgency-high"; urgencyLabel = "Past"; }
    else if (days <= 5)  { urgencyClass = "urgency-high"; urgencyLabel = `${days}d — urgent!`; dotStyle = "background:var(--pink)"; }
    else if (days <= 14) { urgencyClass = "urgency-med";  urgencyLabel = `${days}d away`;       dotStyle = "background:var(--amber)"; }

    const hasOutline = !!exam.courseOutline;

    return `
      <div class="exam-card" data-id="${exam.id}">
        <div class="exam-left">
          <div class="exam-dot" style="${dotStyle}"></div>
          <div>
            <div class="exam-course">${exam.courseName}
              ${hasOutline ? `<span class="outline-badge">outline ✓</span>` : ""}
            </div>
            <div class="exam-date">${dateLabel}</div>
          </div>
        </div>
        <div style="display:flex;align-items:center;gap:10px">
          <span class="exam-urgency ${urgencyClass}">${urgencyLabel}</span>
          <button onclick="deleteExam(${exam.id})" style="background:none;border:none;color:var(--text3);cursor:pointer;font-size:18px;line-height:1;padding:2px 6px;" title="Remove">×</button>
        </div>
      </div>
    `;
  }).join("");
}

async function deleteExam(examId) {
  try {
    const res = await fetch(`${BASE_URL}/api/exam/${examId}?userId=${encodeURIComponent(userId)}`, { method: "DELETE" });
    if (res.ok) await loadExams();
  } catch (err) { console.error("Delete failed", err); }
}

// ─── Quiz Setup Modal (question count picker) ───
let currentQuiz = null;
let pendingQuizParams = null; // { planDay, courseName, task }

function openQuizSetup(planDay, courseName, task) {
  pendingQuizParams = { planDay, courseName, task };

  openModal(`Quiz Setup — ${courseName}`, `
    <div class="quiz-setup">
      <p class="quiz-setup-label">How many questions do you want?</p>
      <p class="quiz-setup-hint">Minimum 10 questions. More questions = more thorough review.</p>

      <div class="question-count-row">
        <button class="count-btn" onclick="adjustCount(-5)">−5</button>
        <div class="count-display" id="questionCountDisplay">10</div>
        <button class="count-btn" onclick="adjustCount(5)">+5</button>
      </div>

      <div class="count-presets">
        <button class="preset-btn" onclick="setCount(10)">10</button>
        <button class="preset-btn" onclick="setCount(15)">15</button>
        <button class="preset-btn" onclick="setCount(20)">20</button>
        <button class="preset-btn" onclick="setCount(25)">25</button>
        <button class="preset-btn" onclick="setCount(30)">30</button>
      </div>

      <div class="quiz-setup-info">
        <span>📘 ${courseName}</span>
        <span>📝 ${task}</span>
      </div>

      <button class="action-btn" style="width:100%;margin-top:16px;padding:12px" onclick="startQuiz()">
        Generate Quiz
      </button>
    </div>
  `);
}

let selectedQuestionCount = 10;

function adjustCount(delta) {
  selectedQuestionCount = Math.max(10, selectedQuestionCount + delta);
  document.getElementById("questionCountDisplay").textContent = selectedQuestionCount;
}

function setCount(n) {
  selectedQuestionCount = Math.max(10, n);
  document.getElementById("questionCountDisplay").textContent = selectedQuestionCount;

  // Highlight active preset
  document.querySelectorAll(".preset-btn").forEach(btn => {
    btn.classList.toggle("preset-active", parseInt(btn.textContent) === n);
  });
}

// ─── Start Quiz (after setup) ───
async function startQuiz() {
  if (!pendingQuizParams) return;
  const { planDay, courseName, task } = pendingQuizParams;
  const count = selectedQuestionCount;

  openModal(`Generating ${count} questions…`, `
    <div class="quiz-loading">
      <div class="typing-dots"><span></span><span></span><span></span></div>
      <p>AI is generating <strong>${count} questions</strong> for <strong>${courseName}</strong>…</p>
      <p style="font-size:12px;color:var(--text3);margin-top:6px">This may take a moment</p>
    </div>
  `);

  try {
    const res = await fetch(`${BASE_URL}/api/quiz/generate`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ userId, courseName, task, planDay, questionCount: count })
    });

    if (!res.ok) throw new Error("Quiz generation failed");
    const data = await res.json();

    currentQuiz = {
      quizSessionId: data.quizSessionId,
      planDay,
      courseName,
      task,
      questions: data.questions,
      answers: new Array(data.questions.length).fill(-1)
    };

    renderQuizQuestions();
  } catch (err) {
    updateModalBody(`<p style="color:var(--pink);text-align:center;padding:24px;">⚠️ Could not generate quiz. Please try again.</p>`);
    console.error(err);
  }
}

// ─── Render Quiz Questions ───
function renderQuizQuestions() {
  if (!currentQuiz) return;
  const { questions, courseName, answers } = currentQuiz;
  const total = questions.length;

  const html = `
    <div class="quiz-header-info">
      <span class="plan-course">${courseName}</span>
      <span style="font-size:12px;color:var(--text3);margin-left:10px">${total} questions · 60% to pass</span>
    </div>
    <div class="quiz-progress-mini">
      <div class="quiz-progress-fill" id="quizProgressFill" style="width:0%"></div>
    </div>
    <div class="quiz-questions" id="quizQuestions">
      ${questions.map((q, qi) => `
        <div class="quiz-question" id="qq-${qi}">
          <p class="question-text"><strong>Q${qi + 1}/${total}.</strong> ${escHtml(q.question)}</p>
          <div class="quiz-options">
            ${q.options.map((opt, oi) => `
              <button class="quiz-option ${answers[qi] === oi ? 'selected' : ''}"
                onclick="selectAnswer(${qi}, ${oi}, ${total})">
                <span class="option-letter">${['A','B','C','D'][oi]}</span>
                ${escHtml(opt)}
              </button>
            `).join("")}
          </div>
        </div>
      `).join("")}
    </div>
    <button class="action-btn quiz-submit-btn" onclick="submitQuiz()" id="quizSubmitBtn">
      Submit Answers
    </button>
  `;

  updateModalBody(html);
}

function selectAnswer(questionIndex, optionIndex, total) {
  if (!currentQuiz) return;
  currentQuiz.answers[questionIndex] = optionIndex;

  const qEl = document.getElementById(`qq-${questionIndex}`);
  qEl.querySelectorAll(".quiz-option").forEach((btn, oi) => {
    btn.classList.toggle("selected", oi === optionIndex);
  });

  // Update mini progress bar
  const answered = currentQuiz.answers.filter(a => a !== -1).length;
  const pct = Math.round((answered / total) * 100);
  const fill = document.getElementById("quizProgressFill");
  if (fill) fill.style.width = pct + "%";
}

// ─── Submit Quiz ───
async function submitQuiz() {
  if (!currentQuiz) return;

  const unanswered = currentQuiz.answers.filter(a => a === -1).length;
  if (unanswered > 0) {
    alert(`Please answer all ${unanswered} remaining question(s) before submitting.`);
    return;
  }

  const btn = document.getElementById("quizSubmitBtn");
  if (btn) { btn.disabled = true; btn.textContent = "Grading…"; }

  try {
    const res = await fetch(`${BASE_URL}/api/quiz/submit`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({
        userId,
        quizSessionId: currentQuiz.quizSessionId,
        answers: currentQuiz.answers
      })
    });

    if (!res.ok) {
      const msg = await res.text();
      throw new Error(msg || "Submit failed");
    }
    const result = await res.json();
    renderQuizResult(result);

    if (result.passed) {
      progressMap[progressKey(currentQuiz.planDay, currentQuiz.courseName)] = true;
      updateProgressBar();

      document.querySelectorAll(`.plan-row[data-day="${currentQuiz.planDay}"]`).forEach(row => {
        if (row.dataset.course === currentQuiz.courseName) {
          row.classList.add("plan-row-done");
          const actions = row.querySelector(".plan-actions");
          if (actions) actions.innerHTML = `<span class="done-badge">✅ Done</span>`;
        }
      });
    }
  } catch (err) {
    console.error(err);
    alert(err.message || "Could not submit quiz. Please try again.");
    if (btn) { btn.disabled = false; btn.textContent = "Submit Answers"; }
  }
}

// ─── Quiz Result ───
function renderQuizResult(result) {
  const pct = Math.round((result.score / result.total) * 100);
  const color = result.passed ? "var(--green)" : "var(--pink)";

  const html = `
    <div class="quiz-result">
      <div class="result-score" style="color:${color}">${result.score}/${result.total}</div>
      <div class="result-pct" style="color:${color}">${pct}%</div>
      <p class="result-feedback">${result.feedbackMessage}</p>

      <div class="result-breakdown">
        ${result.questions.map((q, qi) => {
          const chosen = currentQuiz.answers[qi];
          const correct = q.correctIndex;
          const isRight = chosen === correct;
          return `
            <div class="result-question ${isRight ? 'result-correct' : 'result-wrong'}">
              <p><strong>Q${qi + 1}.</strong> ${escHtml(q.question)}</p>
              <p class="result-answer">
                Your answer: <span style="color:${isRight ? 'var(--green)' : 'var(--pink)'}">${escHtml(q.options[chosen] ?? '—')}</span>
                ${!isRight ? `&nbsp;·&nbsp; Correct: <span style="color:var(--green)">${escHtml(q.options[correct])}</span>` : ''}
              </p>
            </div>
          `;
        }).join("")}
      </div>

      <div style="display:flex;gap:10px;margin-top:20px;justify-content:center">
        ${!result.passed ? `<button class="quiz-btn" onclick="openQuizSetup('${esc(currentQuiz.planDay)}','${esc(currentQuiz.courseName)}','${esc(currentQuiz.task || '')}')">Try Again</button>` : ''}
        <button class="action-btn" onclick="closeModal()">Close</button>
      </div>
    </div>
  `;

  updateModalBody(html);
}

// ─── Modal Helpers ───
function openModal(title, bodyHtml) {
  document.getElementById("modalTitle").textContent = title;
  document.getElementById("modalBody").innerHTML = bodyHtml;
  document.getElementById("quizModal").classList.remove("hidden");
  // Reset count on each new setup
  selectedQuestionCount = 10;
}

function updateModalBody(html) {
  document.getElementById("modalTitle").textContent =
    currentQuiz ? `Quiz — ${currentQuiz.courseName}` : "Quiz";
  document.getElementById("modalBody").innerHTML = html;
}

function closeModal() {
  document.getElementById("quizModal").classList.add("hidden");
  currentQuiz = null;
  pendingQuizParams = null;
}

function handleModalClick(e) {
  if (e.target.id === "quizModal") closeModal();
}