// NutriAI Dashboard
// Developer : Aslı Polat

const sendBtn = document.getElementById("sendBtn");
const messageInput = document.getElementById("messageInput");
const chatBox = document.getElementById("chatBox");
const welcomeScreen = document.getElementById("welcomeScreen");

const newChatBtn = document.getElementById("newChatBtn");
const historyBtn = document.getElementById("historyBtn");
const favoriteBtn = document.getElementById("favoriteBtn");
const healthBtn = document.getElementById("healthBtn");
const settingsBtn = document.getElementById("settingsBtn");
const logoutBtn = document.getElementById("logoutBtn");

const attachBtn = document.getElementById("attachBtn");
const pdfInput = document.getElementById("pdfInput");

const healthModal = document.getElementById("healthModal");
const saveHealthBtn = document.getElementById("saveHealthBtn");
const closeHealthBtn = document.getElementById("closeHealthBtn");

const settingsModal = document.getElementById("settingsModal");
const closeSettingsBtn = document.getElementById("closeSettingsBtn");
const settingDarkMode = document.getElementById("settingDarkMode");


const trackerBtn = document.getElementById("trackerBtn");


const scaleBox = document.getElementById("scaleBox");
const scaleToggleBtn = document.getElementById("scaleToggleBtn");
const scaleCancelBtn = document.getElementById("scaleCancelBtn");
const scaleSubmitBtn = document.getElementById("scaleSubmitBtn");
const scaleFoodName = document.getElementById("scaleFoodName");
const scaleWeight = document.getElementById("scaleWeight");

const DEFAULT_AVATAR = "images/images.png";
function authHeaders() {
    const token = localStorage.getItem("nutriai_token");
    return token ? { "Authorization": "Bearer " + token } : {};
}

let uploadedFileName = null;
let currentConversationId = generateConversationId();
let lastQuestion = "";
let isSending = false;
let guestId = localStorage.getItem("nutriai_guestId");
if (!guestId) {
    guestId = crypto.randomUUID();
    localStorage.setItem("nutriai_guestId", guestId);
}

function generateConversationId() {
    return "conv_" + Date.now() + "_" + Math.random().toString(36).substring(2, 9);
}

async function saveChatMessage(role, content) {
    const userId = localStorage.getItem("nutriai_userId");
    if (!userId || userId === "guest") return;

    try {
        await fetch("/api/chathistory/save", {
            method: "POST",
            headers: { "Content-Type": "application/json", ...authHeaders() },
            body: JSON.stringify({
                conversationId: currentConversationId,
                role: role,
                content: content
            })
        });
    } catch (err) {
        console.error("Sohbet kaydedilemedi:", err);
    }
}


window.onload = function () {

    const savedName = localStorage.getItem("nutriai_user");

    if (savedName) {
        const profileNameEl = document.getElementById("profileName");
        const welcomeNameEl = document.getElementById("welcomeName");

        if (profileNameEl) profileNameEl.textContent = savedName;
        if (welcomeNameEl) welcomeNameEl.textContent = `Merhaba ${savedName} `;
    }
    const userId = localStorage.getItem("nutriai_userId");
    const photo = localStorage.getItem("nutriai_profilePhoto");

    if (userId === "guest") {
        setProfilePhoto(DEFAULT_AVATAR);
    }
    else if (photo && photo.trim() !== "") {
        setProfilePhoto(photo);
    }
    else {
        setProfilePhoto(DEFAULT_AVATAR);
    }

    function setProfilePhoto(path) {
        const image = document.getElementById("profilePhoto");
        const fallback = document.getElementById("profileFallback");

        if (!image) return;

        image.src = (!path || path.trim() === "") ? DEFAULT_AVATAR : path;
        image.style.display = "block";

        if (fallback) {
            fallback.style.display = "none";
        }
    }


    function hideWelcomeScreen() {
        if (welcomeScreen) welcomeScreen.style.display = "none";
    }


    function addUserMessage(text) {
        const row = document.createElement("div");
        row.className = "message-row user";

        const bubble = document.createElement("div");
        bubble.className = "message user";
        bubble.innerHTML = text;

        row.appendChild(bubble);
        chatBox.appendChild(row);
        chatBox.scrollIntoView({ behavior: "smooth", block: "end" });
    }


    function addAIMessage(text) {
        const row = document.createElement("div");
        row.className = "message-row ai";

        const bubble = document.createElement("div");
        bubble.className = "message ai";
        bubble.innerHTML = `${text}<div class="fav-row"><button class="fav-btn">🤍 Favorile</button></div>`;

        row.appendChild(bubble);
        chatBox.appendChild(row);
        chatBox.scrollIntoView({ behavior: "smooth", block: "end" });

        const favBtn = bubble.querySelector(".fav-btn");
        favBtn.onclick = async function () {
            await saveFavorite(lastQuestion, text, favBtn);
        };
    }

    async function saveFavorite(question, answer, btnEl) {
        const userId = localStorage.getItem("nutriai_userId");

        if (!userId || userId === "guest") {
            showToast("Favorilere ekleyebilmek için üye girişi yapmalısın.", "info");
            return;
        }

        try {
            const res = await fetch("/api/favorites/add", {
                method: "POST",
                headers: { "Content-Type": "application/json", ...authHeaders() },
                body: JSON.stringify({ question: question, answer: answer })
            });

            const data = await res.json();

            if (data.success) {
                btnEl.textContent = " Favorilendi";
                btnEl.disabled = true;
            }
        } catch (err) {
            showToast("Favorilere eklenirken hata oluştu: " + err.message, "error");
        }
    }


    function addAIMessageWithImage(text, imagePath) {
        const row = document.createElement("div");
        row.className = "message-row ai";

        const bubble = document.createElement("div");
        bubble.className = "message ai";

        bubble.innerHTML = `
        <img src="${imagePath}" alt="Dürüm ve Bulut" style="width: 120px; height: 120px; border-radius: 50%; object-fit: cover; display: block; margin-bottom: 10px;">
        ${text}
    `;

        row.appendChild(bubble);
        chatBox.appendChild(row);
        chatBox.scrollIntoView({ behavior: "smooth", block: "end" });
    }


    function addAIMessageWithSources(text, sources) {
        const row = document.createElement("div");
        row.className = "message-row ai";

        const bubble = document.createElement("div");
        bubble.className = "message ai";

        const userId = localStorage.getItem("nutriai_userId") || "guest";

        let sourcesHtml = sources.map(s =>
            `<a class="source-tag" href="/uploads/${encodeURIComponent(userId)}/${encodeURIComponent(s)}" target="_blank" rel="noopener"> ${s}</a>`
        ).join("");

        bubble.innerHTML = `
        ${text}
        <div class="sources-row">${sourcesHtml}</div>
    `;

        row.appendChild(bubble);
        chatBox.appendChild(row);
        chatBox.scrollIntoView({ behavior: "smooth", block: "end" });
    }
    function addAIMessageWithQuote(text, quote, sourceFile, pageNumber, sourceUserId) {
        const row = document.createElement("div");
        row.className = "message-row ai";

        const bubble = document.createElement("div");
        bubble.className = "message ai";

    
        const pdfUrl = `/uploads/${encodeURIComponent(sourceUserId)}/${encodeURIComponent(sourceFile)}#page=${pageNumber}`;

        bubble.innerHTML = `
        ${text}
        <a class="quote-box" href="${pdfUrl}" target="_blank" rel="noopener">
      
            "${quote}"
        </a>
        <div class="fav-row"><button class="fav-btn"> Favorile 🤍</button></div>
    `;

        row.appendChild(bubble);
        chatBox.appendChild(row);
        chatBox.scrollIntoView({ behavior: "smooth", block: "end" });

        const favBtn = bubble.querySelector(".fav-btn");
        favBtn.onclick = async function () {
            await saveFavorite(lastQuestion, text, favBtn);
        };
    }



    function thinkingAnimation() {
        const row = document.createElement("div");
        row.className = "message-row ai";
        row.id = "thinking";

        const bubble = document.createElement("div");
        bubble.className = "message ai";
        bubble.innerHTML = document.body.classList.contains("fistik-mode")
            ? "Fıstık düşünüyor..."
            : "Dürüm ve Bulut düşünüyor...";

        row.appendChild(bubble);
        chatBox.appendChild(row);
        chatBox.scrollIntoView({ behavior: "smooth", block: "end" });
    }

    async function sendMessage() {

        if (isSending) return;

        const text = messageInput.value.trim();
        if (text == "") return;

        isSending = true;
        hideWelcomeScreen();
        addUserMessage(text);
        lastQuestion = text;
        saveChatMessage("user", text);
        messageInput.value = "";
        thinkingAnimation();

        try {
            const endpoint = uploadedFileName ? "/api/nutriai/ask-with-pdf" : "/api/nutriai/ask";
            const userId = localStorage.getItem("nutriai_userId") || "guest";

            const bodyData = {
                question: text,
                userId: userId,
                guestId: guestId,
                conversationId: currentConversationId,
                persona: document.body.classList.contains("fistik-mode") ? "fistik" : "durum-bulut"
            };

            const res = await fetch(endpoint, {
                method: "POST",
                headers: { "Content-Type": "application/json", ...authHeaders() },
                body: JSON.stringify(bodyData)
            });

            const data = await res.json();

            const thinkingEl = document.getElementById("thinking");
            if (thinkingEl) thinkingEl.remove();

            if (res.status === 403 && data.requiresRegistration) {
                addAIMessage(`${data.message}<div class="fav-row"><a href="index.html">Giriş Yap / Üye Ol</a></div>`);
                return;
            }
            if (data.answer) {
                if (data.needsSource && data.confusedImage) {
                    addAIMessageWithImage(data.answer, data.confusedImage);
                } else if (data.quoteText && data.quoteSourceFile) {
                    addAIMessageWithQuote(data.answer, data.quoteText, data.quoteSourceFile, data.quotePageNumber, data.quoteSourceUserId);
                } else {
                    addAIMessage(data.answer);
                }
                saveChatMessage("ai", data.answer);
            } else {
                addAIMessage(data.title || "Bir hata oluştu, tekrar dener misin?");
            }
        } catch (err) {
            const thinkingEl = document.getElementById("thinking");
            if (thinkingEl) thinkingEl.remove();
            addAIMessage(" Sunucuya bağlanılamadı: " + err.message);
        } finally {
            isSending = false;
        }
    }


    sendBtn.onclick = function () {
        sendMessage();
    };


    messageInput.addEventListener("keydown", function (e) {
        if (e.key === "Enter") {
            sendMessage();
        }
    });


    
    const quickCardQuestions = [
        "Genel olarak sağlıklı beslenme için nelere dikkat etmeliyim?",
        "Diyabet hastalarının beslenmesinde nelere dikkat etmeli, hangi besinlerden kaçınmalıyım?",
        "Tansiyon (hipertansiyon) hastalığında hangi besinler sakıncalı, nelere dikkat etmeliyim?",
        null 
    ];

    document.querySelectorAll(".card").forEach(function (card, index) {
        card.onclick = function () {
            const question = quickCardQuestions[index];
            if (question) {
                messageInput.value = question;
                sendMessage();
            } else {
                hideWelcomeScreen();
                addAIMessage(" Harika seçim! Aşağıdaki ataç ikonuna tıklayarak ilgili PDF'i yükleyebilirsin, Dürüm ile Bulut hemen okuyup sana yardımcı olsun.");
            }
        };
    });


    newChatBtn.onclick = function () {
        exitFistikMode();
        chatBox.innerHTML = "";
        if (welcomeScreen) welcomeScreen.style.display = "block";
        currentConversationId = generateConversationId();
    };


    historyBtn.onclick = async function () {
        const userId = localStorage.getItem("nutriai_userId");

        if (!userId || userId === "guest") {
            showToast("Sohbet geçmişini görebilmek için üye girişi yapmalısın.", "info");
            return;
        }

        try {
            const res = await fetch("/api/chathistory/conversations", { headers: authHeaders() });
            const conversations = await res.json();

            hideWelcomeScreen();
            chatBox.innerHTML = "";

            if (conversations.length === 0) {
                addAIMessage("Henüz kayıtlı bir sohbet geçmişin yok.");
                return;
            }

            addAIMessage(" Geçmiş sohbetlerin (birine tıklayarak açabilirsin):");

            conversations.forEach(conv => {
                const row = document.createElement("div");
                row.className = "message-row ai";

                const bubble = document.createElement("div");
                bubble.className = "message ai history-item";
                bubble.style.cursor = "pointer";

                const dateStr = new Date(conv.lastMessageAt).toLocaleString("tr-TR");
                bubble.innerHTML = ` <strong>${conv.firstQuestion}</strong><br><small>${conv.messageCount} mesaj · ${dateStr}</small>`;

                bubble.onclick = () => loadConversation(conv.conversationId);

                row.appendChild(bubble);
                chatBox.appendChild(row);
            });

            chatBox.scrollIntoView({ behavior: "smooth", block: "end" });
        } catch (err) {
            addAIMessage("Sohbet geçmişi yüklenirken hata oluştu: " + err.message);
        }
    };


    async function loadConversation(conversationId) {
        try {
            const res = await fetch(`/api/chathistory/conversation/${conversationId}`, { headers: authHeaders() });
            const messages = await res.json();

            chatBox.innerHTML = "";
            currentConversationId = conversationId;

            messages.forEach(msg => {
                if (msg.role === "user") {
                    addUserMessage(msg.content);
                } else {
                    addAIMessage(msg.content);
                }
            });

            chatBox.scrollIntoView({ behavior: "smooth", block: "end" });
        } catch (err) {
            addAIMessage("Sohbet yüklenirken hata oluştu: " + err.message);
        }
    }


    favoriteBtn.onclick = async function () {
        const userId = localStorage.getItem("nutriai_userId");

        if (!userId || userId === "guest") {
            showToast("Favorilerini görebilmek için üye girişi yapmalısın.", "info");
            return;
        }

        try {
            const res = await fetch("/api/favorites", { headers: authHeaders() });
            const favorites = await res.json();

            hideWelcomeScreen();
            chatBox.innerHTML = "";

            if (favorites.length === 0) {
                addAIMessage("Henüz favorilediğin bir cevap yok. Beğendiğin cevapların altındaki 🤍 butonuna tıklayarak buraya ekleyebilirsin.");
            } else {
                addAIMessage(` ${favorites.length} favori cevabın var:`);
                favorites.forEach(fav => {
                    addUserMessage(fav.question);
                    addAIMessage(fav.answer);
                });
            }
        } catch (err) {
            addAIMessage("Favoriler yüklenirken hata oluştu: " + err.message);
        }
    };


    settingsBtn.onclick = function () {
        const savedName = localStorage.getItem("nutriai_user") || "Misafir";
        document.getElementById("settingsUsername").textContent = savedName;
        settingDarkMode.checked = document.body.classList.contains("dark-mode");
        settingsModal.style.display = "flex";
    };

    document.getElementById("profilePicWrapper")?.addEventListener("click", function () {
        const userId = localStorage.getItem("nutriai_userId");
        if (!userId || userId === "guest") {
            showToast("Profil fotoğrafı için üye girişi yapmalısın.", "info");
            return;
        }
        document.getElementById("profilePhotoInput").click();
    });

    document.getElementById("profilePhotoInput")?.addEventListener("change", async function () {
        const userId = localStorage.getItem("nutriai_userId");
        const file = this.files?.[0];
        if (!userId || userId === "guest") return showToast("Profil fotoğrafı için üye girişi yapmalısın.", "info");
        if (!file) return;
        const form = new FormData(); form.append("file", file);
        const response = await fetch(`/api/auth/profile-photo/${userId}`, { method: "POST", headers: authHeaders(), body: form });
        const data = await response.json();
        if (!response.ok) return showToast(data.message || "Fotoğraf yüklenemedi.", "error");
        localStorage.setItem("nutriai_profilePhoto", data.profilePhotoPath);
        setProfilePhoto(data.profilePhotoPath);
        showToast("Profil fotoğrafın güncellendi.", "success");
    });

    closeSettingsBtn.onclick = function () {
        settingsModal.style.display = "none";
    };

    settingDarkMode.addEventListener("change", function () {
        if (this.checked) {
            document.body.classList.add("dark-mode");
            localStorage.setItem("nutriai_darkMode", "true");
        } else {
            document.body.classList.remove("dark-mode");
            localStorage.setItem("nutriai_darkMode", "false");
        }
    });


    logoutBtn.onclick = function () {
        localStorage.removeItem("nutriai_user");
        localStorage.removeItem("nutriai_userId");
        localStorage.removeItem("nutriai_hasUploadedPdf");
        localStorage.removeItem("nutriai_profilePhoto");
        localStorage.removeItem("nutriai_token");
        window.location.href = "index.html";
    };


    healthBtn.onclick = async function () {
        const userId = localStorage.getItem("nutriai_userId");

        if (!userId || userId === "guest") {
            showToast("Sağlık bilgilerini kaydedebilmek için üye girişi yapmalısın.", "info");
            return;
        }

        try {
            const res = await fetch("/api/health", { headers: authHeaders() });
            const data = await res.json();

            document.getElementById("hasDiabetes").checked = data.hasDiabetes || false;
            document.getElementById("hasHypertension").checked = data.hasHypertension || false;
            document.getElementById("hasCeliac").checked = data.hasCeliac || false;
            document.getElementById("hasGlutenSensitivity").checked = data.hasGlutenSensitivity || false;
            document.getElementById("hasHashimoto").checked = data.hasHashimoto || false;
            document.getElementById("healthHeight").value = data.heightCm ?? "";
            document.getElementById("healthWeight").value = data.weightKg ?? "";
            document.getElementById("healthAge").value = data.age ?? "";
            document.getElementById("healthNotes").value = data.notes || "";

            healthModal.style.display = "flex";
        } catch (err) {
            showToast("Sağlık bilgileri yüklenirken hata oluştu: " + err.message, "error");
        }
    };

    closeHealthBtn.onclick = function () {
        healthModal.style.display = "none";
    };

    saveHealthBtn.onclick = async function () {
        const userId = localStorage.getItem("nutriai_userId");

        const heightVal = document.getElementById("healthHeight").value;
        const weightVal = document.getElementById("healthWeight").value;
        const ageVal = document.getElementById("healthAge").value;

        const payload = {
            hasDiabetes: document.getElementById("hasDiabetes").checked,
            hasHypertension: document.getElementById("hasHypertension").checked,
            hasCeliac: document.getElementById("hasCeliac").checked,
            hasGlutenSensitivity: document.getElementById("hasGlutenSensitivity").checked,
            hasHashimoto: document.getElementById("hasHashimoto").checked,
            heightCm: heightVal === "" ? null : parseFloat(heightVal),
            weightKg: weightVal === "" ? null : parseFloat(weightVal),
            age: ageVal === "" ? null : parseInt(ageVal),
            notes: document.getElementById("healthNotes").value
        };
        try {
            const res = await fetch("/api/health/save", {
                method: "POST",
                headers: { "Content-Type": "application/json", ...authHeaders() },
                body: JSON.stringify(payload)
            });

            const data = await res.json();

            if (data.success) {
                showToast("Sağlık bilgilerin kaydedildi!", "success");
                healthModal.style.display = "none";
            } else {
                showToast(data.message || "Bir hata oluştu, tekrar dener misin?", "error");
            }
        } catch (err) {
            showToast("Kaydetme sırasında hata oluştu: " + err.message, "error");
        }
    };


    
    function enterFistikMode() {
        document.body.classList.add("fistik-mode");
        const logoImg = document.getElementById("durum");
        if (logoImg) logoImg.src = "images/fis.png";
        messageInput.placeholder = "Fıstık'a bir soru sor...";
        startFistikBird();
    }

    function exitFistikMode() {
        document.body.classList.remove("fistik-mode");
        const logoImg = document.getElementById("durum");
        if (logoImg) logoImg.src = "images/ask.png";
        messageInput.placeholder = "Dürüm ve Bulut'a bir soru sor...";
        stopFistikBird();
    }

  
    let fistikBirdInterval = null;

    function moveFistikBirdTo(x, y) {
        const bird = document.getElementById("fistikBird");
        if (!bird) return;
        bird.style.left = Math.max(10, x) + "px";
        bird.style.top = Math.max(10, y) + "px";
    }

    function flyFistikBirdToRandomSpot() {
        const margin = 70;
        const x = margin + Math.random() * (window.innerWidth - margin * 2);
        const y = margin + Math.random() * (window.innerHeight - margin * 2 - 80);
        moveFistikBirdTo(x, y);
    }

    function landFistikBirdOnButton() {
        const candidates = Array.from(document.querySelectorAll(
            ".fistik-btn-water, #lookupFoodBtn, #addFoodBtn, #sendBtn, #trackerBtn, .fistik-btn-add"
        )).filter(el => el.offsetParent !== null);

        if (candidates.length === 0) {
            flyFistikBirdToRandomSpot();
            return;
        }

        const target = candidates[Math.floor(Math.random() * candidates.length)];
        const rect = target.getBoundingClientRect();
        moveFistikBirdTo(rect.left + rect.width / 2 - 23, rect.top - 44);
    }

    function startFistikBird() {
        flyFistikBirdToRandomSpot();
        if (fistikBirdInterval) clearInterval(fistikBirdInterval);
        fistikBirdInterval = setInterval(function () {
            if (Math.random() < 0.55) landFistikBirdOnButton();
            else flyFistikBirdToRandomSpot();
        }, 4500);
    }

    function stopFistikBird() {
        if (fistikBirdInterval) {
            clearInterval(fistikBirdInterval);
            fistikBirdInterval = null;
        }
    }

    
    (function attachFistikBirdInteraction() {
        const bird = document.getElementById("fistikBird");
        if (!bird) return;

        function startle() {
            bird.classList.add("fistik-bird-startled");
            setTimeout(() => bird.classList.remove("fistik-bird-startled"), 500);

           
            if (Math.random() < 0.5) flyFistikBirdToRandomSpot();
            else landFistikBirdOnButton();
        }

        bird.addEventListener("mouseenter", startle);
        bird.addEventListener("click", startle);
    })();

    function setNumberInput(id, value) {
        const el = document.getElementById(id);
        if (!el) return;
        el.value = (value === undefined || value === null || Number.isNaN(value)) ? "" : value;
    }

    async function loadTrackerData() {
        const userId = localStorage.getItem("nutriai_userId");
        const foodEntriesList = document.getElementById("foodEntriesList");
        if (!foodEntriesList) return; // panel artık ekranda değilse sessizce çık

        try {
            const res = await fetch("/api/tracker/day", { headers: authHeaders() });
            const data = await res.json();

            document.getElementById("statCalories").textContent = Math.round(data.totals.calories || 0);
            document.getElementById("statProtein").textContent = Math.round(data.totals.proteinG || 0);
            document.getElementById("statCarbs").textContent = Math.round(data.totals.carbsG || 0);
            document.getElementById("statFat").textContent = Math.round(data.totals.fatG || 0);
            document.getElementById("statSugar").textContent = Math.round(data.totals.sugarG || 0);
            document.getElementById("statSalt").textContent = (data.totals.saltG || 0).toFixed(1);
            document.getElementById("statWater").textContent = data.totals.waterMl || 0;

            foodEntriesList.innerHTML = "";

            if (data.foodEntries.length === 0) {
                foodEntriesList.innerHTML = `<p style="font-size:12px; color:#7A8F4A; text-align:center;">Bugün henüz bir öğün eklemedin.</p>`;
                return;
            }

            data.foodEntries.forEach(entry => {
                const row = document.createElement("div");
                row.className = "fistik-entry-row";
                row.innerHTML = `
                    <div>
                        <strong>${entry.foodName}</strong> — ${entry.calories} kcal
                        <div class="fistik-entry-macros">P: ${entry.proteinG}g · K: ${entry.carbsG}g · Y: ${entry.fatG}g · Ş: ${entry.sugarG ?? 0}g · T: ${entry.saltG ?? 0}g</div>
                    </div>
                    <button class="fistik-entry-delete" data-id="${entry.id}" title="Sil">
                        <i class="fa-solid fa-trash"></i>
                    </button>
                `;
                row.querySelector(".fistik-entry-delete").onclick = async function () {
                    await fetch(`/api/tracker/food/${entry.id}`, { method: "DELETE", headers: authHeaders() });
                    loadTrackerData();
                };
                foodEntriesList.appendChild(row);
            });
        } catch (err) {
            showToast("Takip verileri yüklenirken hata oluştu: " + err.message, "error");
        }
    }

    function renderTrackerPanel() {
        const todayStr = new Date().toLocaleDateString("tr-TR", { day: "numeric", month: "long", year: "numeric" });

        chatBox.innerHTML = `
            <div class="fistik-panel">
                <div class="fistik-header">
                    <img src="images/fisko.png" alt="Fıstık" class="fistik-avatar">
                    <div>
                        <h2>Fıstık'la Kalori & Su Takibi</h2>
                        <p>${todayStr}</p>
                    </div>
                </div>

                <div class="fistik-summary">
                    <div class="fistik-stat"><span id="statCalories">0</span><label>kcal</label></div>
                    <div class="fistik-stat"><span id="statProtein">0</span><label>protein (g)</label></div>
                    <div class="fistik-stat"><span id="statCarbs">0</span><label>karb. (g)</label></div>
                    <div class="fistik-stat"><span id="statFat">0</span><label>yağ (g)</label></div>
                    <div class="fistik-stat"><span id="statSugar">0</span><label>şeker (g)</label></div>
                    <div class="fistik-stat"><span id="statSalt">0</span><label>tuz (g)</label></div>
                </div>

                <div class="fistik-water">
                    <div class="fistik-water-row">
                        <i class="fa-solid fa-droplet"></i>
                        <span><strong id="statWater">0</strong> ml su içtin</span>
                    </div>
                    <div class="fistik-water-buttons">
                        <button class="fistik-btn-water" data-ml="250">+250ml</button>
                        <button class="fistik-btn-water" data-ml="500">+500ml</button>
                        <button class="fistik-btn-water" data-ml="1000">+1L</button>
                    </div>
                </div>

                <hr class="fistik-divider">

                <h3>Yeni Öğün Ekle</h3>
                <div class="fistik-food-form">
                    <input type="text" id="foodNameInput" placeholder="Gıda adı (örn: yulaf ezmesi)">
                    <div class="fistik-lookup-row">
                        <input type="number" id="foodWeightInput" placeholder="Gram (örn: 100)">
                        <button id="lookupFoodBtn" type="button" class="fistik-btn-lookup">
                            <i class="fa-solid fa-magnifying-glass"></i> Hesapla
                        </button>
                    </div>
                    <div class="fistik-macros-row">
                        <div class="fistik-macro-field">
                            <label for="foodCaloriesInput">Kalori</label>
                            <input type="number" id="foodCaloriesInput" placeholder="0">
                        </div>
                        <div class="fistik-macro-field">
                            <label for="foodProteinInput">Protein (g)</label>
                            <input type="number" id="foodProteinInput" placeholder="0">
                        </div>
                        <div class="fistik-macro-field">
                            <label for="foodCarbsInput">Karb. (g)</label>
                            <input type="number" id="foodCarbsInput" placeholder="0">
                        </div>
                        <div class="fistik-macro-field">
                            <label for="foodFatInput">Yağ (g)</label>
                            <input type="number" id="foodFatInput" placeholder="0">
                        </div>
                        <div class="fistik-macro-field">
                            <label for="foodSugarInput">Şeker (g)</label>
                            <input type="number" id="foodSugarInput" placeholder="0">
                        </div>
                        <div class="fistik-macro-field">
                            <label for="foodSaltInput">Tuz (g)</label>
                            <input type="number" id="foodSaltInput" placeholder="0">
                        </div>
                    </div>
                    <button id="addFoodBtn" class="fistik-btn-add">Ekle</button>
                </div>

                <div id="foodEntriesList" class="fistik-entries-list"></div>
            </div>
        `;

        document.querySelectorAll(".fistik-btn-water").forEach(btn => {
            btn.onclick = async function () {
                const userId = localStorage.getItem("nutriai_userId");
                const amountMl = parseInt(this.dataset.ml);

                try {
                    await fetch("/api/tracker/water", {
                        method: "POST",
                        headers: { "Content-Type": "application/json", ...authHeaders() },
                        body: JSON.stringify({ amountMl: amountMl })
                    });
                    showToast(`+${amountMl}ml su eklendi `, "success");
                    loadTrackerData();
                } catch (err) {
                    showToast("Su eklenirken hata oluştu: " + err.message, "error");
                }
            };
        });

        document.getElementById("lookupFoodBtn").onclick = async function () {
            const btn = this;
            const foodName = document.getElementById("foodNameInput").value.trim();
            const weight = parseFloat(document.getElementById("foodWeightInput").value);

            if (!foodName || !weight || weight <= 0) {
                showToast("Önce gıda adı ve gram gir.", "error");
                return;
            }

            btn.disabled = true;
            btn.innerHTML = '<i class="fa-solid fa-spinner fa-spin"></i>';

            try {
                const res = await fetch("/api/tracker/food-lookup", {
                    method: "POST",
                    headers: { "Content-Type": "application/json", ...authHeaders() },
                    body: JSON.stringify({ foodName: foodName, weightGrams: weight })
                });
                const data = await res.json();

                if (!data.found) {
                    showToast(data.message || "Bu gıda için bilgi bulunamadı, değerleri elle girebilirsin.", "info");
                    return;
                }

                
                setNumberInput("foodCaloriesInput", data.calories);
                setNumberInput("foodProteinInput", data.proteinG);
                setNumberInput("foodCarbsInput", data.carbsG);
                setNumberInput("foodFatInput", data.fatG);
                setNumberInput("foodSugarInput", data.sugarG);
                setNumberInput("foodSaltInput", data.saltG);

                
                showToast(`${foodName} için değerler dolduruldu `, "success");
            } catch (err) {
                showToast("Hesaplama sırasında hata oluştu: " + err.message, "error");
            } finally {
                btn.disabled = false;
                btn.innerHTML = '<i class="fa-solid fa-magnifying-glass"></i> Hesapla';
            }
        };

        document.getElementById("addFoodBtn").onclick = async function () {
            const userId = localStorage.getItem("nutriai_userId");
            const foodName = document.getElementById("foodNameInput").value.trim();
            const calories = parseFloat(document.getElementById("foodCaloriesInput").value) || 0;
            const proteinG = parseFloat(document.getElementById("foodProteinInput").value) || 0;
            const carbsG = parseFloat(document.getElementById("foodCarbsInput").value) || 0;
            const fatG = parseFloat(document.getElementById("foodFatInput").value) || 0;
            const sugarG = parseFloat(document.getElementById("foodSugarInput").value) || 0;
            const saltG = parseFloat(document.getElementById("foodSaltInput").value) || 0;

            if (!foodName) {
                showToast("Lütfen bir gıda adı gir.", "error");
                return;
            }

            try {
                await fetch("/api/tracker/food", {
                    method: "POST",
                    headers: { "Content-Type": "application/json", ...authHeaders() },
                    body: JSON.stringify({
                        foodName: foodName,
                        calories: calories,
                        proteinG: proteinG,
                        carbsG: carbsG,
                        fatG: fatG,
                        sugarG: sugarG,
                        saltG: saltG
                    })
                });

                document.getElementById("foodNameInput").value = "";
                document.getElementById("foodWeightInput").value = "";
                document.getElementById("foodCaloriesInput").value = "";
                document.getElementById("foodProteinInput").value = "";
                document.getElementById("foodCarbsInput").value = "";
                document.getElementById("foodFatInput").value = "";
                document.getElementById("foodSugarInput").value = "";
                document.getElementById("foodSaltInput").value = "";

                showToast(`${foodName} eklendi `, "success");
                loadTrackerData();
            } catch (err) {
                showToast("Öğün eklenirken hata oluştu: " + err.message, "error");
            }
        };

        
        function triggerLookupOnEnter(e) {
            if (e.key === "Enter") {
                e.preventDefault();
                document.getElementById("lookupFoodBtn").click();
            }
        }
        document.getElementById("foodNameInput").addEventListener("keydown", triggerLookupOnEnter);
        document.getElementById("foodWeightInput").addEventListener("keydown", triggerLookupOnEnter);

        loadTrackerData();
    }

    trackerBtn.onclick = function () {
        const userId = localStorage.getItem("nutriai_userId");

        if (!userId || userId === "guest") {
            showToast("Kalori/su takibi için üye girişi yapmalısın.", "info");
            return;
        }

        hideWelcomeScreen();
        enterFistikMode();
        renderTrackerPanel();
    };


    attachBtn.onclick = function () {
        pdfInput.click();
    };

    pdfInput.addEventListener("change", async function () {
        const files = pdfInput.files;
        if (!files || files.length === 0) return;

        hideWelcomeScreen();
        addAIMessage(`📎 ${files.length} dosya yükleniyor, biraz bekle...`);

        const userId = localStorage.getItem("nutriai_userId") || "guest";
        const formData = new FormData();

        for (let i = 0; i < files.length; i++) {
            formData.append("files", files[i]);
        }
        formData.append("knowledgeUserId", userId);

        try {
            const res = await fetch("/api/nutriai/upload", { method: "POST", body: formData });

            let data;
            try {
                data = await res.json();
            } catch {
                data = { message: "Sunucudan geçersiz yanıt alındı." };
            }

            if (res.ok) {
                uploadedFileName = "multiple";
                localStorage.setItem("nutriai_hasUploadedPdf", "true");

                let summary = ` ${data.length} dosya başarıyla yüklendi:<br>`;
                data.forEach(item => {
                    summary += `• ${item.fileName} (${item.chunkCount} parça)<br>`;
                });
                summary += "Artık bu belgelere soru sorabilirsin.";

                addAIMessage(summary);
            } else {
                addAIMessage("Yükleme başarısız: " + (data.message || JSON.stringify(data)));
            }
        } catch (err) {
            addAIMessage("Yükleme sırasında hata: " + err.message);
        }
    });

    

    scaleToggleBtn.onclick = function () {
        scaleBox.style.display = scaleBox.style.display === "none" ? "flex" : "none";
        if (scaleBox.style.display === "flex") scaleFoodName.focus();
    };

    scaleCancelBtn.onclick = function () {
        scaleBox.style.display = "none";
        scaleFoodName.value = "";
        scaleWeight.value = "";
    };

    scaleSubmitBtn.onclick = async function () {
        const foodName = scaleFoodName.value.trim();
        const weight = parseFloat(scaleWeight.value);

        if (!foodName || !weight || weight <= 0) {
            showToast("Lütfen geçerli bir gıda adı ve gram değeri girin.", "error");
            return;
        }

        hideWelcomeScreen();
        scaleBox.style.display = "none";
        addUserMessage(`⚖️ ${weight}g ${foodName} tarttım, yiyebilir miyim?`);
        thinkingAnimation();

        try {
            const res = await fetch("/api/nutriai/ask-with-scale", {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify({ foodName: foodName, weightGrams: weight })
            });

            const data = await res.json();

            const thinkingEl = document.getElementById("thinking");
            if (thinkingEl) thinkingEl.remove();

            addScaleAnswerMessage(data.answer, foodName, weight);
        } catch (err) {
            const thinkingEl = document.getElementById("thinking");
            if (thinkingEl) thinkingEl.remove();
            addAIMessage(" Sorgu sırasında hata: " + err.message);
        }

        scaleFoodName.value = "";
        scaleWeight.value = "";
    };

    function addScaleAnswerMessage(text, foodName, weight) {
        const row = document.createElement("div");
        row.className = "message-row ai";

        const bubble = document.createElement("div");
        bubble.className = "message ai";

        const userId = localStorage.getItem("nutriai_userId");
        const canTrack = userId && userId !== "guest";

        bubble.innerHTML = `
        ${text}
        <div class="fav-row">
            ${canTrack ? '<button class="track-btn">Öğün listeme ekle</button>' : ''}
        </div>
    `;

        row.appendChild(bubble);
        chatBox.appendChild(row);
        chatBox.scrollIntoView({ behavior: "smooth", block: "end" });

        const trackBtn = bubble.querySelector(".track-btn");
        if (trackBtn) {
            trackBtn.onclick = async function () {
                trackBtn.disabled = true;
                trackBtn.textContent = "Ekleniyor...";
                await addScaledFoodToTracker(foodName, weight, userId);
                trackBtn.textContent = "Eklendi";
            };
        }
    }

    async function addScaledFoodToTracker(foodName, weight, userId) {
        try {
            const lookupRes = await fetch("/api/tracker/food-lookup", {
                method: "POST",
                headers: { "Content-Type": "application/json", ...authHeaders() },
                body: JSON.stringify({ foodName: foodName, weightGrams: weight })
            });
            const lookupData = await lookupRes.json();

            if (!lookupData.found) {
                showToast("Bu gıda için besin verisi bulunamadı, listeye eklenemedi.", "error");
                return;
            }

            await fetch("/api/tracker/food", {
                method: "POST",
                headers: { "Content-Type": "application/json", ...authHeaders() },
                body: JSON.stringify({
                    foodName: foodName,
                    calories: lookupData.calories,
                    proteinG: lookupData.proteinG,
                    carbsG: lookupData.carbsG,
                    fatG: lookupData.fatG,
                    sugarG: lookupData.sugarG || 0,
                    saltG: lookupData.saltG || 0
                })
            });

            showToast(`${foodName} günlük takibine eklendi 🌿`, "success");

            if (document.body.classList.contains("fistik-mode")) {
                loadTrackerData();
            }
        } catch (err) {
            showToast("Takibe eklenirken hata oluştu: " + err.message, "error");
        }
    } async function updateScaleWeight() {
        try {
            const response = await fetch("/api/scale/weight");

            if (!response.ok) {
                throw new Error("Tartı API'sine ulaşılamadı.");
            }

            const data = await response.json();

            const weightInput = document.getElementById("scaleWeight");

            if (weightInput) {
                weightInput.value = data.raw;
            }

        } catch (error) {
            console.error("Tartı bağlantı hatası:", error);
        }
    }

    setInterval(updateScaleWeight, 1000);

    updateScaleWeight();
}