const API = '/api/transactions';
const $ = id => document.getElementById(id);
const euro = n => n.toLocaleString('el-GR', { style: 'currency', currency: 'EUR' });

let editingId = null;   // null = νέα κίνηση

// ---------- Επικοινωνία με το API ----------
async function request(url, method = 'GET', body) {
  const res = await fetch(url, {
    method,
    headers: { 'Content-Type': 'application/json' },
    body: body && JSON.stringify(body)
  });
  if (!res.ok) throw new Error(await res.text() || res.statusText);
  return method === 'GET' ? res.json() : null;
}

// Εκτελεί μια αλλαγή, ανανεώνει τη λίστα και δείχνει τυχόν σφάλμα
async function run(action) {
  $('error').textContent = '';
  try {
    if (action) await action();
    await load();
  } catch (e) {
    $('error').textContent = 'Σφάλμα: ' + e.message;
  }
}

function monthQuery() {
  const [year, month] = $('month').value.split('-').map(Number);
  return `year=${year}&month=${month}`;
}

// ---------- Εμφάνιση ----------
async function load() {
  if (!$('month').value) return;
  const data = await request(`${API}?${monthQuery()}`);
  $('income').textContent = euro(data.income);
  $('expenses').textContent = euro(data.expenses);
  $('balance').textContent = euro(data.balance);
  $('rows').replaceChildren(...data.items.map(createRow));
}

function createRow(t) {
  const row = document.createElement('tr');
  const sign = t.type === 'Income' ? '+' : '-';
  [t.date, t.description ?? '', sign + euro(t.amount)]
    .forEach(text => row.insertCell().textContent = text);

  row.insertCell().append(
    createButton('Επεξεργασία', () => edit(t)), ' ',
    createButton('Διαγραφή', () => run(async () => {
      await request(`${API}/${t.id}`, 'DELETE');
      if (editingId === t.id) clearForm();
    })));
  return row;
}

function createButton(text, onClick) {
  const button = document.createElement('button');
  button.textContent = text;
  button.onclick = onClick;
  return button;
}

// ---------- Φόρμα ----------
function edit(t) {
  editingId = t.id;
  $('amount').value = t.amount;
  $('date').value = t.date;
  $('type').value = t.type;
  $('description').value = t.description ?? '';
  $('save').textContent = 'Αποθήκευση';
  $('cancel').hidden = false;
}

function clearForm() {
  editingId = null;
  $('amount').value = $('description').value = '';
  $('save').textContent = 'Προσθήκη';
  $('cancel').hidden = true;
}

// ---------- Ενέργειες ----------
$('form').onsubmit = e => {
  e.preventDefault();
  run(async () => {
    const body = {
      amount: Number($('amount').value),
      date: $('date').value,
      type: $('type').value,
      description: $('description').value
    };
    await request(editingId ? `${API}/${editingId}` : API, editingId ? 'PUT' : 'POST', body);
    $('month').value = body.date.slice(0, 7);
    clearForm();
  });
};

$('reset').onclick = () => {
  if (!confirm('Να διαγραφούν ΟΛΕΣ οι κινήσεις του μήνα;')) return;
  run(async () => {
    await request(`${API}/month?${monthQuery()}`, 'DELETE');
    clearForm();
  });
};

$('cancel').onclick = clearForm;
$('month').onchange = () => run();

// ---------- Εκκίνηση ----------
const today = new Date().toLocaleDateString('en-CA');   // YYYY-MM-DD
$('date').value = today;
$('month').value = today.slice(0, 7);
run();
