(() => {
    const toggleBtn = document.getElementById("vetChatbotToggleBtn");
    const closeBtn = document.getElementById("vetChatbotCloseBtn");
    const expandBtn = document.getElementById("vetChatbotExpandBtn");
    const clearBtn = document.getElementById("vetChatbotClearBtn");
    const iconExpand = document.getElementById("vetIconExpand");
    const iconShrink = document.getElementById("vetIconShrink");
    const panel = document.getElementById("vetChatbotPanel");
    const messagesBox = document.getElementById("vetChatbotMessages");
    const form = document.getElementById("vetChatbotForm");
    const input = document.getElementById("vetChatbotInput");
    const sendBtn = document.getElementById("vetChatbotSendBtn");
    const modLabel = document.getElementById("vetChatbotMod");

    if (!toggleBtn || !panel || !form) return;

    const hosgeldinMesaji =
        "Merhaba! Klinik hizmetleri, uygun randevu saatleri, aşı takvimi veya yeni randevu oluşturma konularında bana sorabilirsiniz.";

    function panelAcKapa(ac) {
        panel.classList.toggle("d-none", !ac);
        toggleBtn.setAttribute("aria-expanded", ac ? "true" : "false");
        if (ac) {
            input.focus();
            enAltaKaydir();
        }
    }

    function boyutDegistir(buyut) {
        panel.classList.toggle("vet-chatbot-expanded", buyut);
        if (expandBtn) {
            expandBtn.setAttribute("aria-pressed", buyut ? "true" : "false");
            expandBtn.setAttribute("title", buyut ? "Pencereyi küçült" : "Pencereyi büyüt");
            expandBtn.setAttribute("aria-label", buyut ? "Pencereyi küçült" : "Pencereyi büyüt");
        }
        if (iconExpand && iconShrink) {
            iconExpand.classList.toggle("d-none", buyut);
            iconShrink.classList.toggle("d-none", !buyut);
        }
        enAltaKaydir();
        input.focus();
    }

    function sohbetiTemizle() {
        messagesBox.textContent = "";
        mesajEkle(hosgeldinMesaji, "bot");
        input.focus();
    }

    function enAltaKaydir() {
        messagesBox.scrollTop = messagesBox.scrollHeight;
    }

    function mesajEkle(metin, kimden, araclar = []) {
        const satir = document.createElement("div");
        satir.className = `vet-msg ${kimden === "user" ? "vet-msg-user" : "vet-msg-bot"}`;
        satir.textContent = metin;

        if (kimden === "bot" && araclar.length > 0) {
            const bilgi = document.createElement("div");
            bilgi.className = "vet-msg-meta";
            bilgi.textContent = `Araç: ${araclar.join(", ")}`;
            satir.appendChild(bilgi);
        }

        messagesBox.appendChild(satir);
        enAltaKaydir();
        return satir;
    }

    async function mesajGonder(metin) {
        const temiz = metin.trim();
        if (!temiz) return;

        mesajEkle(temiz, "user");
        input.value = "";
        input.disabled = true;
        sendBtn.disabled = true;

        const yukleniyor = mesajEkle("Yazıyor...", "bot");

        try {
            const yanit = await fetch("/api/asistan/sohbet", {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify({ mesaj: temiz })
            });

            yukleniyor.remove();

            if (!yanit.ok) {
                mesajEkle("Üzgünüm, şu an yanıt alınamadı. Lütfen tekrar deneyin.", "bot");
                return;
            }

            const veri = await yanit.json();
            if (veri.mod) {
                modLabel.textContent = veri.mod;
            }
            mesajEkle(veri.yanit || "Yanıt üretilemedi.", "bot", veri.kullanilanAraclar || []);
        } catch {
            yukleniyor.remove();
            mesajEkle("Sunucuya bağlanılamadı. Lütfen bağlantınızı kontrol edin.", "bot");
        } finally {
            input.disabled = false;
            sendBtn.disabled = false;
            input.focus();
        }
    }

    toggleBtn.addEventListener("click", () => {
        const kapaliMi = panel.classList.contains("d-none");
        panelAcKapa(kapaliMi);
    });

    closeBtn.addEventListener("click", () => panelAcKapa(false));

    if (expandBtn) {
        expandBtn.addEventListener("click", () => {
            const suAnBuyukMu = panel.classList.contains("vet-chatbot-expanded");
            boyutDegistir(!suAnBuyukMu);
        });
    }

    if (clearBtn) {
        clearBtn.addEventListener("click", sohbetiTemizle);
    }

    // Esc tuşu: önce büyükse küçültür, normalse kapatır
    document.addEventListener("keydown", (e) => {
        if (e.key !== "Escape" || panel.classList.contains("d-none")) return;

        if (panel.classList.contains("vet-chatbot-expanded")) {
            boyutDegistir(false);
        } else {
            panelAcKapa(false);
        }
    });

    form.addEventListener("submit", (e) => {
        e.preventDefault();
        mesajGonder(input.value);
    });

    document.querySelectorAll(".vet-quick-btn").forEach((btn) => {
        btn.addEventListener("click", () => {
            const hazirMesaj = btn.getAttribute("data-msg");
            if (hazirMesaj) mesajGonder(hazirMesaj);
        });
    });
})();