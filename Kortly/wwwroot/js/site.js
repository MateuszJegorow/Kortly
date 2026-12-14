const menuButton = document.querySelector('.toggle-nav');
const menu = document.getElementById('main-menu');
menuButton.addEventListener('click', () => {
    const open = menu.classList.toggle('open');
    menuButton.setAttribute('aria-expanded', open);
});

document.querySelectorAll('.dismiss').forEach(button => {
    button.addEventListener('click', () => button.parentElement.remove());
});

const confirmation = document.getElementById('confirmation');
document.querySelectorAll('form[data-confirm]').forEach(form => {
    form.addEventListener('submit', event => {
        if (form.dataset.confirmed) return;
        event.preventDefault();
        confirmation.querySelector('p').textContent = form.dataset.confirm;
        confirmation.returnValue = 'no';
        confirmation.onclose = () => {
            if (confirmation.returnValue !== 'yes') return;
            form.dataset.confirmed = 'yes';
            form.requestSubmit(event.submitter);
            delete form.dataset.confirmed;
        };
        confirmation.showModal();
    });
});

document.querySelectorAll('.reveal').forEach(button => {
    button.addEventListener('click', () => {
        const input = button.previousElementSibling;
        const show = input.type === 'password';
        input.type = show ? 'text' : 'password';
        button.setAttribute('aria-pressed', show);
        button.setAttribute('aria-label', show ? 'Ukryj hasło' : 'Pokaż hasło');
        button.querySelector('use').setAttribute('href', show ? '#i-eye-off' : '#i-eye');
    });
});

function validate(input, error) {
    input.setCustomValidity(error);
    const message = document.querySelector('[data-valmsg-for="' + input.name + '"]');
    message.classList.toggle('field-validation-error', Boolean(error));
    message.textContent = error;
}

const register = document.getElementById('register');
if (register) {
    const password = register.elements.Password;
    const repeat = register.elements.ConfirmPassword;
    const check = () => {
        const value = password.value;
        const strong = value.length >= 8 && /[a-z]/.test(value) && /[A-Z]/.test(value) && /[0-9]/.test(value);
        validate(password, value && !strong ? 'Hasło nie spełnia jeszcze wymagań.' : '');
        validate(repeat, repeat.value && repeat.value !== value ? 'Hasła muszą być takie same.' : '');
    };
    password.addEventListener('input', check);
    repeat.addEventListener('input', check);
}

const booking = document.getElementById('booking');
if (booking) {
    const phone = booking.elements.Phone;
    phone.addEventListener('input', () => {
        const valid = /^\+?[0-9](?:[ -]?[0-9]){8,14}$/.test(phone.value);
        validate(phone, phone.value && !valid ? phone.dataset.valRegex : '');
    });

    const dates = document.getElementById('dates');
    const hours = booking.elements.TimeSlotId;
    const options = Array.from(hours.options);
    const updateSummary = () => {
        document.getElementById('summary-date').textContent = dates.selectedOptions[0].textContent;
        document.getElementById('summary-hour').textContent = hours.selectedOptions[0].textContent;
    };
    const updateHours = () => {
        const selected = hours.value;
        const available = options.filter(option => option.dataset.day === dates.value);
        hours.replaceChildren(...available);
        if (available.some(option => option.value === selected)) hours.value = selected;
        else hours.selectedIndex = 0;
        updateSummary();
    };
    for (const option of options) option.textContent = option.dataset.hour;
    document.getElementById('play-date').hidden = false;
    dates.addEventListener('change', updateHours);
    hours.addEventListener('change', updateSummary);
    updateHours();
}
