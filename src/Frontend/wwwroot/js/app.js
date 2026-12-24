// Progressive enhancement: everything except copying links and previewing images works without it.
const placeholder = "/images/posts/placeholder.svg";

function usePlaceholder(image) {
    image.removeAttribute("srcset");
    image.alt = "";
    image.src = placeholder;
}

for (const image of document.querySelectorAll("img[data-fallback]")) {
    image.addEventListener("error", () => usePlaceholder(image), { once: true });
    // It may have failed before this script ran.
    if (image.complete && image.naturalWidth === 0) {
        usePlaceholder(image);
    }
}

const announcer = document.getElementById("announcer");

for (const button of document.querySelectorAll("button[data-share]")) {
    button.hidden = false;
    button.addEventListener("click", async () => {
        const url = new URL(button.dataset.share, location.origin).href;
        announcer.textContent = "";
        try {
            await navigator.clipboard.writeText(url);
            announcer.textContent = "Link copiado.";
        } catch {
            announcer.textContent = `Não foi possível copiar. Endereço do post: ${url}`;
        }
    });
}

const fileInput = document.querySelector("input[data-preview]");
if (fileInput) {
    const preview = document.getElementById(fileInput.dataset.preview);
    const remove = document.getElementById("remove-image");
    const warning = document.getElementById("image-warning");

    const show = () => {
        const file = fileInput.files[0];
        const tooBig = file && file.size > 5 * 1024 * 1024;
        warning.textContent = tooBig ? "A imagem deve ter no máximo 5 MB." : "";
        if (tooBig) {
            fileInput.value = "";
        }

        URL.revokeObjectURL(preview.src);
        const chosen = fileInput.files[0];
        preview.src = chosen ? URL.createObjectURL(chosen) : placeholder;
        preview.alt = chosen ? "Prévia da imagem escolhida" : "";
        remove.hidden = !chosen;
    };

    fileInput.addEventListener("change", show);
    remove.addEventListener("click", () => {
        fileInput.value = "";
        show();
        fileInput.focus();
    });
}
