const schedule = document.querySelector('.schedule');
const picker = document.getElementById('day-picker');
const days = document.getElementById('day-list');
const earlier = document.getElementById('earlier');
const later = document.getElementById('later');
const courts = document.getElementById('courts');
const month = document.querySelector('.month-picker span');
const shortWeek = matchMedia('(max-width: 700px)');
const week = matchMedia('(max-width: 950px)');
let current = picker.value;
let request;

const count = () => shortWeek.matches ? 3 : week.matches ? 5 : 7;
const capitalize = text => text[0].toUpperCase() + text.slice(1);
// Używamy dat bez godziny, aby zmiana czasu nie przesuwała dni w kalendarzu.
function addDays(date, shift) {
    const day = new Date(date);
    day.setUTCDate(day.getUTCDate() + shift);
    return day.toISOString().slice(0, 10);
}

function displayDate(date, format) {
    return new Date(date).toLocaleDateString('pl-PL', { ...format, timeZone: 'UTC' });
}

function drawWeek() {
    const distance = (Date.parse(current) - Date.parse(picker.min)) / 86400000;
    const first = addDays(current, -(distance % count()));
    earlier.disabled = first === picker.min;
    later.disabled = addDays(first, count()) > picker.max;
    month.textContent = capitalize(displayDate(current, { month: 'long', year: 'numeric' }));
    picker.value = current;
    days.replaceChildren();
    for (let i = 0; i < count(); i++) {
        const date = addDays(first, i);
        if (date > picker.max) break;
        const link = document.createElement('a');
        link.className = 'day';
        link.href = '?date=' + date;
        link.dataset.date = date;
        if (date === current) link.setAttribute('aria-current', 'date');
        const label = document.createElement('span');
        label.textContent = date === picker.min ? 'Dzisiaj' : capitalize(displayDate(date, {
            weekday: shortWeek.matches ? 'short' : 'long'
        }));
        const number = document.createElement('strong');
        number.textContent = displayDate(date, { day: '2-digit', month: 'short' });
        link.append(label, number);
        days.append(link);
    }
}

async function selectDate(date) {
    if (!date || date < picker.min || date > picker.max) {
        picker.value = current;
        return;
    }
    request?.abort();
    request = new AbortController();
    const focusDay = days.contains(document.activeElement);
    current = date;
    drawWeek();
    if (focusDay) days.querySelector('[aria-current]').focus({ preventScroll: true });
    courts.setAttribute('aria-busy', 'true');
    try {
        const response = await fetch(schedule.dataset.endpoint + '?date=' + date, {
            signal: request.signal, cache: 'no-store'
        });
        if (!response.ok) throw new Error();
        const fragment = await response.text();
        if (current !== date) return;
        courts.innerHTML = fragment;
        history.replaceState(null, '', '?date=' + date);
        courts.removeAttribute('aria-busy');
    } catch (error) {
        if (error.name !== 'AbortError') location.assign('?date=' + date);
    }
}

days.addEventListener('click', event => {
    const link = event.target.closest('a');
    if (!link || event.metaKey || event.ctrlKey) return;
    event.preventDefault();
    selectDate(link.dataset.date);
});
earlier.addEventListener('click', () => selectDate(addDays(days.firstChild.dataset.date, -count())));
later.addEventListener('click', () => selectDate(addDays(days.firstChild.dataset.date, count())));
picker.addEventListener('change', () => selectDate(picker.value));
picker.addEventListener('click', () => {
    if (picker.showPicker) picker.showPicker();
});
week.addEventListener('change', drawWeek);
shortWeek.addEventListener('change', drawWeek);
window.addEventListener('pageshow', event => {
    if (event.persisted) selectDate(current);
});
drawWeek();
