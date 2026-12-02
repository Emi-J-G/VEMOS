
function GetMensajes(idConversacion) {
    fetch(`/Options/ObtenerMensajes?idConversacion=${idConversacion}`)
        .then(response => response.json())
        .then(data => {
            const messages = document.getElementById("chat-messages");
            if (!messages) return;
        }
    );
}

document.addEventListener("DOMContentLoaded", function () {
    /** @type {HTMLDivElement|null} */
    const messages = document.getElementById("chat-messages");

    /** @type {HTMLFormElement|null} */
    const compose = document.getElementById("chat-compose");

    if (!messages || !compose) {
        return;
    }

    messages.scrollTop = messages.scrollHeight;

    compose.addEventListener("submit", async function (event) {
        event.preventDefault();

        const input = document.getElementById("chat-text");
        const texto = input ? input.value.trim() : "";

        if (texto === "") {
            return;
        }

        var emptyMessage = messages.querySelector(".chat-empty-messages");
        if (emptyMessage) {
            emptyMessage.remove();
        }

        const contenedor = document.createElement("div");
        contenedor.className = "chat-message own";

        const parrafo = document.createElement("p");
        parrafo.textContent = texto;

        const hora = document.createElement("time");
        const ahora = new Date();
        hora.textContent = ahora.toLocaleTimeString([], {
            hour: "2-digit",
            minute: "2-digit"
        });

        contenedor.appendChild(parrafo);
        contenedor.appendChild(hora);
        messages.appendChild(contenedor);
        messages.scrollTop = messages.scrollHeight;

        input.value = "";
        input.focus();

        const formData = new FormData(compose);
        const response = await fetch(compose.action, {
            method: "POST",
            body: formData
        }).catch(function () {
            return null;
        });

        if (!response || !response.ok) {
            contenedor.remove();
            input.value = texto;
        }
    });
});
