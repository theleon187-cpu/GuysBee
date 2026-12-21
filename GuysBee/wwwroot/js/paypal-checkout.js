document.addEventListener('DOMContentLoaded', function () {
    var host = document.querySelector('[data-gb-paypal]');
    if (!host || !window.paypal) return;
    var error = host.querySelector('[data-gb-paypal-error]');
    var token = host.querySelector('input[name="__RequestVerificationToken"]');
    var number = host.getAttribute('data-order-number');

    function showError(message) {
        if (!error) return;
        error.textContent = message || 'Le paiement n’a pas pu être finalisé.';
        error.hidden = false;
    }

    function post(handler, body) {
        var data = new URLSearchParams(body || {});
        return fetch('/Commande/Confirmation/' + encodeURIComponent(number) + '?handler=' + handler, {
            method: 'POST',
            headers: { 'Content-Type': 'application/x-www-form-urlencoded', 'RequestVerificationToken': token ? token.value : '' },
            body: data.toString()
        }).then(function (response) {
            return response.json().then(function (payload) {
                if (!response.ok) throw new Error(payload.error || 'Erreur de paiement.');
                return payload;
            });
        });
    }

    paypal.Buttons({
        createOrder: function () {
            return post('CreatePayPal', {}).then(function (payload) { return payload.id; }).catch(function (ex) { showError(ex.message); throw ex; });
        },
        onApprove: function (data) {
            return post('CapturePayPal', { paypalOrderId: data.orderID }).then(function () {
                window.location.reload();
            }).catch(function (ex) { showError(ex.message); throw ex; });
        },
        onCancel: function () { showError('Paiement annulé. Vos inscriptions restent en attente et les places sont temporairement réservées.'); },
        onError: function () { showError(); }
    }).render('#paypal-button-container');
});
