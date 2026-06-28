import React, { useEffect, useMemo, useState } from "react";
import {
  Activity,
  ArrowLeft,
  ArrowRight,
  BarChart3,
  Bell,
  Bird,
  CalendarDays,
  Check,
  CheckCircle2,
  ChevronDown,
  ChevronRight,
  CircleHelp,
  Clock3,
  Download,
  ExternalLink,
  Eye,
  GraduationCap,
  Heart,
  Home,
  Info,
  KeyRound,
  LayoutDashboard,
  Leaf,
  Lock,
  LogOut,
  Mail,
  Map,
  MapPin,
  Menu,
  Minus,
  Phone,
  Plus,
  Search,
  Settings,
  ShieldCheck,
  Sparkles,
  Sprout,
  TicketCheck,
  Trees,
  Users,
  X,
} from "lucide-react";
import {
  Area,
  AreaChart,
  Bar,
  BarChart,
  CartesianGrid,
  Cell,
  Pie,
  PieChart,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from "recharts";
import {
  audienceData,
  events,
  initialBookings,
  monthlyVisits,
  species,
  timeData,
  visitTypes,
} from "./data";
import {
  approveSchoolVisit as approveSchoolVisitApi,
  createBooking as createBookingApi,
  fetchAuditLogs,
  fetchAdminBookings,
  fetchDashboard,
  getAuthSession,
  login as loginApi,
  logout as logoutApi,
  rejectSchoolVisit as rejectSchoolVisitApi,
  updateBookingStatus as updateBookingStatusApi,
} from "./api";

const STORAGE_KEY = "jzt-bookings-v1";

function getStoredBookings() {
  try {
    const saved = JSON.parse(localStorage.getItem(STORAGE_KEY));
    return Array.isArray(saved) ? saved : initialBookings;
  } catch {
    return initialBookings;
  }
}

const FIELD_LIMITS = {
  name: 160,
  schoolResponsibleName: 160,
  email: 180,
  phone: 40,
  city: 120,
};

const suspiciousInputPattern =
  /(--|\/\*|\*\/|<script|<\/script|javascript:|union\s+select|drop\s+table|delete\s+from|insert\s+into|update\s+\w+\s+set|exec\s+)/i;

function normalizeSpaces(value) {
  return String(value || "").trim().replace(/\s+/g, " ");
}

function hasUnsafeContent(value) {
  const normalized = normalizeSpaces(value);
  return /[\u0000-\u001F\u007F]/.test(normalized) || suspiciousInputPattern.test(normalized);
}

function isValidEmail(value) {
  return /^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/i.test(normalizeSpaces(value));
}

function isValidPhone(value) {
  const digits = String(value || "").replace(/\D/g, "");
  return digits.length >= 10 && digits.length <= 13 && (digits.length <= 11 || digits.startsWith("55"));
}

function clampPeople(value, capacity = 40) {
  const parsed = Number.parseInt(value, 10);
  if (Number.isNaN(parsed)) return 1;
  return Math.min(Math.max(parsed, 1), capacity);
}

function toBookingIsoDate(booking) {
  if (booking?.visitDate) return String(booking.visitDate).slice(0, 10);

  const match = String(booking?.date || "").match(/^(\d{2})\/(\d{2})\/(\d{4})$/);
  if (!match) return null;

  return `${match[3]}-${match[2]}-${match[1]}`;
}

function formatIsoDate(date) {
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, "0")}-${String(date.getDate()).padStart(2, "0")}`;
}

function Logo({ inverse = false, compact = false }) {
  return (
    <div className={`brand ${inverse ? "brand--inverse" : ""}`}>
      <div className="brand-mark" aria-hidden="true">
        <span />
        <span />
        <span />
        <span />
        <i />
      </div>
      {!compact && (
        <div className="brand-copy">
          <strong>Jardim Zoobotânico</strong>
          <small>da Caatinga · Tauá</small>
        </div>
      )}
    </div>
  );
}

function Button({
  children,
  variant = "primary",
  icon,
  className = "",
  ...props
}) {
  return (
    <button className={`button button--${variant} ${className}`} {...props}>
      {children}
      {icon}
    </button>
  );
}

function PublicHeader({ page, onNavigate, onOpenBooking }) {
  const [menuOpen, setMenuOpen] = useState(false);
  const links = [
    ["home", "Início"],
    ["programacao", "Programação"],
    ["explorar", "Conheça o Jardim"],
    ["visita", "Planeje sua visita"],
  ];

  const go = (id) => {
    onNavigate(id);
    setMenuOpen(false);
  };

  return (
    <header className="public-header">
      <div className="public-header__inner">
        <button className="logo-button" onClick={() => go("home")}>
          <Logo />
        </button>
        <nav className={menuOpen ? "nav nav--open" : "nav"}>
          {links.map(([id, label]) => (
            <button
              key={id}
              onClick={() => go(id)}
              className={page === id ? "active" : ""}
            >
              {label}
            </button>
          ))}
          <Button
            className="nav-booking"
            onClick={() => {
              onOpenBooking();
              setMenuOpen(false);
            }}
          >
            Agendar visita
          </Button>
        </nav>
        <button
          className="menu-button"
          onClick={() => setMenuOpen((value) => !value)}
          aria-label="Abrir menu"
        >
          {menuOpen ? <X /> : <Menu />}
        </button>
      </div>
    </header>
  );
}

function PublicFooter({ onNavigate }) {
  return (
    <footer className="footer">
      <div className="footer__top">
        <div className="footer-brand">
          <Logo inverse />
          <p>
            Um encontro com a natureza, a educação e a identidade do nosso
            sertão.
          </p>
          <div className="social-row">
            <span>ig</span>
            <span>f</span>
            <span>▶</span>
          </div>
        </div>
        <div>
          <strong>Visite</strong>
          <button onClick={() => onNavigate("programacao")}>Programação</button>
          <button onClick={() => onNavigate("visita")}>Como chegar</button>
          <button onClick={() => onNavigate("visita")}>Dúvidas frequentes</button>
        </div>
        <div>
          <strong>Contato</strong>
          <p>
            <MapPin size={16} /> CE-176, Tauá — CE
          </p>
          <p>
            <Phone size={16} /> (88) 99900-2026
          </p>
          <p>
            <Mail size={16} /> jardim@taua.ce.gov.br
          </p>
        </div>
        <div className="footer-hours">
          <strong>Horários</strong>
          <p>Terça a domingo</p>
          <b>08h às 18h</b>
          <small>Entrada gratuita</small>
        </div>
      </div>
      <div className="footer__bottom">
        <span>© 2026 Prefeitura de Tauá</span>
        <button onClick={() => onNavigate("gestao")}>
          <ShieldCheck size={15} /> Acesso da gestão
        </button>
      </div>
    </footer>
  );
}

function Hero({ onOpenBooking, onNavigate }) {
  return (
    <section className="hero">
      <div className="hero-orbit hero-orbit--one" />
      <div className="hero-orbit hero-orbit--two" />
      <div className="hero__content">
        <div className="hero__copy">
          <div className="eyebrow eyebrow--light">
            <Sparkles size={16} /> Natureza que acolhe e ensina
          </div>
          <h1>
            Viva a Caatinga
            <br />
            <em>de perto.</em>
          </h1>
          <p>
            Descubra espécies, histórias e experiências que conectam você ao
            coração do nosso sertão.
          </p>
          <div className="hero__actions">
            <Button onClick={onOpenBooking} variant="coral" icon={<ArrowRight />}>
              Agendar minha visita
            </Button>
            <Button
              onClick={() => onNavigate("explorar")}
              variant="glass"
              icon={<ChevronRight />}
            >
              Conhecer o Jardim
            </Button>
          </div>
          <div className="hero__facts">
            <span>
              <CheckCircle2 /> Entrada gratuita
            </span>
            <span>
              <CheckCircle2 /> Acessível
            </span>
            <span>
              <CheckCircle2 /> Para todas as idades
            </span>
          </div>
        </div>
        <div className="hero__scene" aria-label="Ilustração da fauna da Caatinga">
          <div className="sun" />
          <div className="cloud cloud--one" />
          <div className="cloud cloud--two" />
          <div className="hill hill--back" />
          <div className="hill hill--front" />
          <div className="cactus cactus--one">🌵</div>
          <div className="cactus cactus--two">🌵</div>
          <div className="mascot mascot--bird">
            <span>🦜</span>
            <b>Jandaya</b>
          </div>
          <div className="mascot mascot--turtle">
            <span>🐢</span>
            <b>Tuca</b>
          </div>
          <div className="mascot mascot--frog">
            <span>🐸</span>
            <b>Cururu</b>
          </div>
          <div className="floating-note">
            <Leaf />
            <div>
              <small>Você sabia?</small>
              <b>A Caatinga só existe no Brasil!</b>
            </div>
          </div>
        </div>
      </div>
      <div className="hero__wave" />
    </section>
  );
}

function HomePage({ onOpenBooking, onNavigate }) {
  return (
    <main>
      <Hero onOpenBooking={onOpenBooking} onNavigate={onNavigate} />

      <section className="quick-info">
        <div>
          <span className="icon-box">
            <Clock3 />
          </span>
          <div>
            <small>Funcionamento</small>
            <strong>Terça a domingo, 08h às 18h</strong>
          </div>
        </div>
        <div>
          <span className="icon-box">
            <TicketCheck />
          </span>
          <div>
            <small>Entrada</small>
            <strong>Gratuita com agendamento</strong>
          </div>
        </div>
        <div>
          <span className="icon-box">
            <MapPin />
          </span>
          <div>
            <small>Localização</small>
            <strong>CE-176, sentido Aeroporto</strong>
          </div>
        </div>
        <button onClick={() => onNavigate("visita")} aria-label="Ver informações">
          <ArrowRight />
        </button>
      </section>

      <section className="section welcome">
        <div className="section-heading">
          <div>
            <span className="eyebrow">Um jardim de descobertas</span>
            <h2>Tem sempre um motivo para voltar.</h2>
          </div>
          <p>
            Ciência, lazer e educação ambiental em experiências pensadas para
            todas as idades.
          </p>
        </div>
        <div className="experience-grid">
          <article className="experience-card experience-card--wide">
            <div className="experience-illustration landscape">
              <span>🌵</span>
              <span>🌳</span>
              <span>🦜</span>
              <span>🪨</span>
            </div>
            <div>
              <span className="mini-tag">Imersão</span>
              <h3>Trilhas da Caatinga</h3>
              <p>
                Caminhe entre espécies nativas e aprenda como a vida floresce no
                semiárido.
              </p>
              <button onClick={() => onNavigate("explorar")}>
                Quero explorar <ArrowRight />
              </button>
            </div>
          </article>
          <article className="experience-card">
            <div className="experience-icon coral">🧒🏽</div>
            <span className="mini-tag">Aprender brincando</span>
            <h3>Educação ambiental</h3>
            <p>Atividades que transformam curiosidade em cuidado.</p>
          </article>
          <article className="experience-card">
            <div className="experience-icon yellow">📷</div>
            <span className="mini-tag">Memórias</span>
            <h3>Encontros especiais</h3>
            <p>Programação cultural, oficinas e momentos em família.</p>
          </article>
        </div>
      </section>

      <section className="section events-preview">
        <div className="section-heading">
          <div>
            <span className="eyebrow">Próximas experiências</span>
            <h2>Já tem coisa boa marcada.</h2>
          </div>
          <Button
            variant="outline"
            onClick={() => onNavigate("programacao")}
            icon={<ArrowRight />}
          >
            Ver programação
          </Button>
        </div>
        <div className="event-grid">
          {events.slice(0, 3).map((event) => (
            <article className="event-card" key={event.id}>
              <div
                className="event-card__visual"
                style={{ background: event.accent }}
              >
                <span>{event.icon}</span>
                <div className="date-card">
                  <b>{event.day}</b>
                  <small>{event.month}</small>
                </div>
              </div>
              <div className="event-card__body">
                <small>{event.category}</small>
                <h3>{event.title}</h3>
                <p>{event.description}</p>
                <div className="event-card__meta">
                  <span>
                    <Clock3 /> {event.time}
                  </span>
                  <span>
                    <Users /> {event.spots} vagas
                  </span>
                </div>
                <button onClick={onOpenBooking}>
                  Reservar vaga <ArrowRight />
                </button>
              </div>
            </article>
          ))}
        </div>
      </section>

      <section className="nature-banner">
        <div className="nature-banner__pattern">✦</div>
        <div>
          <span className="eyebrow eyebrow--light">Nosso impacto em 2026</span>
          <h2>Preservar também é criar vínculos.</h2>
        </div>
        <div className="impact-metrics">
          <div>
            <strong>10,9 mil</strong>
            <span>visitantes recebidos</span>
          </div>
          <div>
            <strong>42</strong>
            <span>escolas participantes</span>
          </div>
          <div>
            <strong>86</strong>
            <span>ações educativas</span>
          </div>
        </div>
      </section>
    </main>
  );
}

function ProgrammingPage({ onOpenBooking }) {
  const [category, setCategory] = useState("Todos");
  const categories = ["Todos", ...new Set(events.map((event) => event.category))];
  const filtered =
    category === "Todos"
      ? events
      : events.filter((event) => event.category === category);

  return (
    <main className="inner-page">
      <section className="page-hero page-hero--events">
        <div>
          <span className="eyebrow eyebrow--light">Agenda do Jardim</span>
          <h1>Experiências para viver e lembrar.</h1>
          <p>
            Escolha uma atividade, reserve seu lugar e venha descobrir a
            Caatinga com a gente.
          </p>
        </div>
        <div className="page-hero__icon">🦜</div>
      </section>
      <section className="section page-section">
        <div className="filter-row">
          {categories.map((item) => (
            <button
              className={category === item ? "active" : ""}
              onClick={() => setCategory(item)}
              key={item}
            >
              {item}
            </button>
          ))}
        </div>
        <div className="event-grid event-grid--full">
          {filtered.map((event) => (
            <article className="event-card" key={event.id}>
              <div
                className="event-card__visual"
                style={{ background: event.accent }}
              >
                <span>{event.icon}</span>
                <div className="date-card">
                  <b>{event.day}</b>
                  <small>{event.month}</small>
                </div>
              </div>
              <div className="event-card__body">
                <small>{event.category}</small>
                <h3>{event.title}</h3>
                <p>{event.description}</p>
                <div className="event-card__meta">
                  <span>
                    <Clock3 /> {event.time}
                  </span>
                  <span>
                    <Users /> {event.spots} vagas
                  </span>
                </div>
                <Button variant="outline" onClick={onOpenBooking}>
                  Reservar vaga
                </Button>
              </div>
            </article>
          ))}
        </div>
      </section>
    </main>
  );
}

function ExplorePage({ onOpenBooking }) {
  const [filter, setFilter] = useState("Todos");
  const visibleSpecies =
    filter === "Todos" ? species : species.filter((item) => item.type === filter);

  return (
    <main className="inner-page">
      <section className="page-hero page-hero--explore">
        <div>
          <span className="eyebrow eyebrow--light">Conheça o Jardim</span>
          <h1>Um pedacinho vivo do nosso sertão.</h1>
          <p>
            Cada espécie conta uma parte da história de resistência, beleza e
            diversidade da Caatinga.
          </p>
        </div>
        <div className="page-hero__icon">🌵</div>
      </section>
      <section className="section page-section">
        <div className="split-intro">
          <div>
            <span className="eyebrow">Biodiversidade</span>
            <h2>Quem vive por aqui</h2>
          </div>
          <p>
            Uma coleção viva que aproxima a população da fauna e da flora
            regional, apoia a educação e fortalece a conservação.
          </p>
        </div>
        <div className="filter-row">
          {["Todos", "Fauna", "Aves", "Flora"].map((item) => (
            <button
              key={item}
              className={filter === item ? "active" : ""}
              onClick={() => setFilter(item)}
            >
              {item}
            </button>
          ))}
        </div>
        <div className="species-grid">
          {visibleSpecies.map((item) => (
            <article className="species-card" key={item.name}>
              <div
                className="species-card__visual"
                style={{ background: item.color }}
              >
                <span>{item.icon}</span>
                <small>{item.type}</small>
              </div>
              <div>
                <h3>{item.name}</h3>
                <i>{item.scientific}</i>
                <p>{item.fact}</p>
              </div>
            </article>
          ))}
        </div>
      </section>
      <section className="section conservation">
        <div className="conservation__visual">
          <span>🌱</span>
          <span>🐝</span>
          <span>🌵</span>
        </div>
        <div>
          <span className="eyebrow">Conservar é agir agora</span>
          <h2>O futuro da Caatinga também passa por você.</h2>
          <p>
            Conhecer é o primeiro passo para cuidar. Nossas visitas mostram como
            atitudes simples protegem a biodiversidade e a vida no semiárido.
          </p>
          <Button onClick={onOpenBooking} icon={<ArrowRight />}>
            Quero viver essa experiência
          </Button>
        </div>
      </section>
    </main>
  );
}

function VisitPage({ onOpenBooking }) {
  const [showMap, setShowMap] = useState(false);

  return (
    <main className="inner-page">
      <section className="page-hero page-hero--visit">
        <div>
          <span className="eyebrow eyebrow--light">Planeje sua visita</span>
          <h1>Tudo pronto para receber você.</h1>
          <p>
            Confira horários, orientações e o caminho para aproveitar cada
            momento.
          </p>
        </div>
        <div className="page-hero__icon">🗺️</div>
      </section>
      <section className="section page-section">
        <div className="visit-layout">
          <div className="visit-main">
            <div className="info-card-grid">
              <article>
                <Clock3 />
                <span>Horário</span>
                <strong>Terça a domingo</strong>
                <p>Das 08h às 18h</p>
              </article>
              <article>
                <TicketCheck />
                <span>Ingresso</span>
                <strong>Entrada gratuita</strong>
                <p>Agende para garantir sua vaga</p>
              </article>
              <article>
                <MapPin />
                <span>Endereço</span>
                <strong>CE-176, Tauá</strong>
                <p>Após o Aeroporto de Tauá</p>
              </article>
              <article>
                <Heart />
                <span>Acessibilidade</span>
                <strong>Jardim para todos</strong>
                <p>Rotas acessíveis e apoio da equipe</p>
              </article>
            </div>
            <div className="rules-card">
              <div className="section-heading section-heading--compact">
                <div>
                  <span className="eyebrow">Antes de vir</span>
                  <h2>Cuidados que fazem bem</h2>
                </div>
              </div>
              <div className="rules-grid">
                {[
                  ["💧", "Traga água", "Hidratação é essencial no nosso clima."],
                  ["🧢", "Use proteção", "Chapéu, protetor solar e roupa leve."],
                  ["🐾", "Observe com carinho", "Não alimente nem toque os animais."],
                  ["♻️", "Deixe só pegadas", "Descarte resíduos nos locais indicados."],
                ].map(([icon, title, text]) => (
                  <div key={title}>
                    <span>{icon}</span>
                    <strong>{title}</strong>
                    <p>{text}</p>
                  </div>
                ))}
              </div>
            </div>
          </div>
          <aside className="booking-aside">
            <div className="booking-aside__art">🌿 🐢 🌵</div>
            <span className="eyebrow">Sua próxima memória</span>
            <h2>Vamos marcar esse encontro?</h2>
            <p>Leva menos de dois minutos e você recebe sua confirmação na hora.</p>
            <Button
              variant="coral"
              onClick={onOpenBooking}
              icon={<ArrowRight />}
            >
              Agendar agora
            </Button>
          </aside>
        </div>
        <div className="route-section">
          <div>
            <span className="eyebrow">Como chegar</span>
            <h2>É fácil encontrar a gente.</h2>
            <p>
              Saindo da Praça da Matriz, siga pela Av. Odilon Aguiar, acesse a
              CE-176 no sentido Aeroporto e acompanhe a sinalização.
            </p>
            <Button
              variant="outline"
              onClick={() => setShowMap(true)}
              icon={<Map />}
            >
              Ver mapa ilustrado
            </Button>
          </div>
          <div className="route-map">
            <div className="route-line" />
            <span className="route-point route-point--start">
              <MapPin /> Centro
            </span>
            <span className="route-point route-point--airport">✈ Aeroporto</span>
            <span className="route-point route-point--end">
              <MapPin /> Jardim
            </span>
          </div>
        </div>
      </section>
      {showMap && (
        <div className="modal-backdrop" onMouseDown={() => setShowMap(false)}>
          <div
            className="map-modal"
            onMouseDown={(event) => event.stopPropagation()}
          >
            <button
              className="modal-close"
              onClick={() => setShowMap(false)}
              aria-label="Fechar mapa"
            >
              <X />
            </button>
            <img src="/como-chegar.png" alt="Mapa de como chegar ao Jardim" />
          </div>
        </div>
      )}
    </main>
  );
}

function BookingModal({ onClose, onComplete, preselectedType }) {
  const [step, setStep] = useState(1);
  const [data, setData] = useState({
    type: preselectedType || "",
    date: "",
    time: "",
    people: 2,
    name: "",
    email: "",
    phone: "",
    city: "Tauá",
    schoolResponsibleName: "",
    accept: false,
  });
  const [errors, setErrors] = useState({});
  const [protocol, setProtocol] = useState("");
  const [completedBooking, setCompletedBooking] = useState(null);
  const [submitting, setSubmitting] = useState(false);
  const today = new Date().toISOString().split("T")[0];
  const isSchoolVisit = data.type === "escolar";

  const update = (field, value) => {
    setData((current) => ({ ...current, [field]: value }));
    setErrors((current) => ({ ...current, [field]: "" }));
  };

  const validate = () => {
    const nextErrors = {};
    if (step === 1 && !data.type) nextErrors.type = "Escolha uma experiência.";
    if (step === 2) {
      if (data.people < 1 || data.people > (selectedType?.capacity || 40)) {
        nextErrors.people = `Informe uma quantidade entre 1 e ${selectedType?.capacity || 40}.`;
      }
      if (!data.date) nextErrors.date = "Escolha uma data.";
      if (!data.time) nextErrors.time = "Escolha um horário.";
    }
    if (step === 3) {
      const fieldsToInspect = [
        ["name", data.name, "Nome"],
        ["email", data.email, "E-mail"],
        ["phone", data.phone, "Telefone"],
        ["city", data.city, "Cidade"],
        ["schoolResponsibleName", data.schoolResponsibleName, "Responsável"],
      ];

      for (const [field, value, label] of fieldsToInspect) {
        if (String(value || "").length > FIELD_LIMITS[field]) {
          nextErrors[field] = `${label} aceita no máximo ${FIELD_LIMITS[field]} caracteres.`;
        }

        if (value && hasUnsafeContent(value)) {
          nextErrors[field] = `${label} possui conteúdo inválido.`;
        }
      }

      if (!isValidEmail(data.email)) nextErrors.email = "Informe um e-mail válido.";
      if (!isValidPhone(data.phone))
        nextErrors.phone = "Informe um telefone/WhatsApp válido com DDD.";

      if (!data.name.trim())
        nextErrors.name = isSchoolVisit
          ? "Informe o nome da escola."
          : "Informe seu nome.";
      if (isSchoolVisit && !data.schoolResponsibleName.trim())
        nextErrors.schoolResponsibleName = "Informe o responsável pela escola.";
      if (!data.email.includes("@")) nextErrors.email = "Informe um e-mail válido.";
      if (data.phone.replace(/\D/g, "").length < 10)
        nextErrors.phone = "Informe um telefone válido.";
      if (!data.accept) nextErrors.accept = "Confirme os termos para continuar.";
    }
    setErrors(nextErrors);
    return Object.keys(nextErrors).length === 0;
  };

  const next = async () => {
    if (!validate()) return;
    if (step < 3) {
      setStep((value) => value + 1);
      return;
    }

    setSubmitting(true);
    try {
      const booking = await onComplete({
        visitType: data.type,
        visitDate: data.date,
        startTime: data.time,
        people: data.people,
        visitorName: normalizeSpaces(data.name),
        visitorEmail: normalizeSpaces(data.email).toLowerCase(),
        visitorPhone: normalizeSpaces(data.phone),
        visitorCity: normalizeSpaces(data.city),
        schoolResponsibleName: normalizeSpaces(data.schoolResponsibleName),
      });

      setProtocol(booking.id);
      setCompletedBooking(booking);
      setStep(4);
    } catch (error) {
      setErrors((current) => ({
        ...current,
        submit:
          error?.message ||
          "Não foi possível confirmar agora. Tente novamente em instantes.",
      }));
    } finally {
      setSubmitting(false);
    }
  };

  const selectedType = visitTypes.find((type) => type.id === data.type);

  return (
    <div className="modal-backdrop">
      <div className="booking-modal">
        <div className="booking-modal__header">
          <div>
            <Logo />
            {step < 4 && (
              <p>
                Etapa {step} de 3 ·{" "}
                {step === 1
                  ? "Escolha a experiência"
                  : step === 2
                    ? "Data e horário"
                    : "Seus dados"}
              </p>
            )}
          </div>
          <button onClick={onClose} aria-label="Fechar">
            <X />
          </button>
        </div>
        {step < 4 && (
          <div className="progress-track">
            <span style={{ width: `${(step / 3) * 100}%` }} />
          </div>
        )}
        <div className="booking-modal__body">
          {step === 1 && (
            <>
              <div className="modal-title">
                <span className="eyebrow">Vamos começar</span>
                <h2>Como você quer viver o Jardim?</h2>
                <p>Você pode alterar essa escolha depois.</p>
              </div>
              <div className="visit-type-grid">
                {visitTypes.map((type) => (
                  <button
                    className={data.type === type.id ? "selected" : ""}
                    onClick={() => update("type", type.id)}
                    key={type.id}
                  >
                    <span
                      className="visit-type-icon"
                      style={{ background: type.color }}
                    >
                      {type.icon}
                    </span>
                    <div>
                      <strong>{type.title}</strong>
                      <p>{type.description}</p>
                      <small>
                        <Clock3 /> {type.duration} · até {type.capacity} pessoas
                      </small>
                    </div>
                    <i>{data.type === type.id && <Check />}</i>
                  </button>
                ))}
              </div>
              {errors.type && <span className="form-error">{errors.type}</span>}
            </>
          )}
          {step === 2 && (
            <>
              <div className="modal-title">
                <span className="eyebrow">Quando nos encontramos?</span>
                <h2>Escolha a melhor data e horário.</h2>
                <p>
                  {selectedType?.icon} {selectedType?.title}
                </p>
              </div>
              <div className="date-time-grid">
                <label>
                  Data da visita
                  <input
                    type="date"
                    min={today}
                    value={data.date}
                    onInput={(event) => update("date", event.currentTarget.value)}
                  />
                  {errors.date && (
                    <span className="form-error">{errors.date}</span>
                  )}
                </label>
                <div>
                  <label>Horário de chegada</label>
                  <div className="time-options">
                    {["08:00", "09:30", "14:00", "15:30"].map((time) => (
                      <button
                        className={data.time === time ? "selected" : ""}
                        onClick={() => update("time", time)}
                        key={time}
                      >
                        {time}
                        <small>
                          {time === "09:30" ? "Poucas vagas" : "Disponível"}
                        </small>
                      </button>
                    ))}
                  </div>
                  {errors.time && (
                    <span className="form-error">{errors.time}</span>
                  )}
                </div>
                <div className="people-selector">
                  <div>
                    <label>
                      {isSchoolVisit ? "Quantidade de alunos" : "Número de visitantes"}
                    </label>
                    <small>
                      {isSchoolVisit ? "Informe apenas os alunos" : "Incluindo crianças"}
                    </small>
                  </div>
                  <div>
                    <button
                      onClick={() =>
                        update("people", Math.max(1, data.people - 1))
                      }
                    >
                      <Minus />
                    </button>
                    <input
                      aria-label={isSchoolVisit ? "Quantidade de alunos" : "Número de visitantes"}
                      inputMode="numeric"
                      min="1"
                      max={selectedType?.capacity || 40}
                      type="number"
                      value={data.people}
                      onChange={(event) =>
                        update("people", clampPeople(event.target.value, selectedType?.capacity || 40))
                      }
                    />
                    <button
                      onClick={() =>
                        update(
                          "people",
                          Math.min(selectedType?.capacity || 40, data.people + 1),
                        )
                      }
                    >
                      <Plus />
                    </button>
                  </div>
                  {errors.people && (
                    <span className="form-error">{errors.people}</span>
                  )}
                </div>
              </div>
            </>
          )}
          {step === 3 && (
            <>
              <div className="modal-title">
                <span className="eyebrow">Quase lá</span>
                <h2>
                  {isSchoolVisit
                    ? "Identifique a escola para análise."
                    : "Quem vai receber a confirmação?"}
                </h2>
                <p>
                  {isSchoolVisit
                    ? "Visitas escolares ficam pendentes até liberação administrativa."
                    : "Usaremos os dados somente para falar sobre esta visita."}
                </p>
              </div>
              <div className="form-grid">
                <label className="field field--full">
                  {isSchoolVisit ? "Nome da escola" : "Nome completo ou instituição"}
                  <input
                    maxLength={FIELD_LIMITS.name}
                    value={data.name}
                    onChange={(event) => update("name", event.target.value)}
                    placeholder={isSchoolVisit ? "Ex.: E.E. Liceu de Tauá" : "Ex.: Maria da Silva"}
                  />
                  {errors.name && (
                    <span className="form-error">{errors.name}</span>
                  )}
                </label>
                {isSchoolVisit && (
                  <label className="field field--full">
                    Responsável pela visita
                    <input
                      maxLength={FIELD_LIMITS.schoolResponsibleName}
                      value={data.schoolResponsibleName}
                      onChange={(event) =>
                        update("schoolResponsibleName", event.target.value)
                      }
                      placeholder="Ex.: Prof. Ana Paula"
                    />
                    {errors.schoolResponsibleName && (
                      <span className="form-error">
                        {errors.schoolResponsibleName}
                      </span>
                    )}
                  </label>
                )}
                <label className="field">
                  {isSchoolVisit ? "E-mail institucional/responsável" : "E-mail"}
                  <input
                    type="email"
                    maxLength={FIELD_LIMITS.email}
                    value={data.email}
                    onChange={(event) => update("email", event.target.value)}
                    placeholder="voce@email.com"
                  />
                  {errors.email && (
                    <span className="form-error">{errors.email}</span>
                  )}
                </label>
                <label className="field">
                  {isSchoolVisit ? "WhatsApp do responsável" : "WhatsApp"}
                  <input
                    inputMode="tel"
                    maxLength={FIELD_LIMITS.phone}
                    value={data.phone}
                    onChange={(event) => update("phone", event.target.value)}
                    placeholder="(88) 99999-9999"
                  />
                  {errors.phone && (
                    <span className="form-error">{errors.phone}</span>
                  )}
                </label>
                <label className="field field--full">
                  Cidade
                  <input
                    maxLength={FIELD_LIMITS.city}
                    value={data.city}
                    onChange={(event) => update("city", event.target.value)}
                  />
                </label>
                <label className="checkbox field--full">
                  <input
                    type="checkbox"
                    checked={data.accept}
                    onChange={(event) => update("accept", event.target.checked)}
                  />
                  <span>
                    {isSchoolVisit
                      ? "Confirmo que a escola solicita análise da visita e autoriza contato por e-mail/WhatsApp."
                      : "Confirmo que li as orientações de visita e autorizo o contato sobre este agendamento."}
                  </span>
                </label>
                {errors.accept && (
                  <span className="form-error">{errors.accept}</span>
                )}
                {errors.submit && (
                  <span className="form-error">{errors.submit}</span>
                )}
              </div>
              <div className="booking-summary">
                <span>{selectedType?.icon}</span>
                <div>
                  <small>Sua visita</small>
                  <strong>
                    {selectedType?.title} · {data.people}{" "}
                    {isSchoolVisit ? "alunos" : "pessoas"}
                  </strong>
                  <p>
                    {new Date(`${data.date}T12:00:00`).toLocaleDateString(
                      "pt-BR",
                    )}{" "}
                    às {data.time}
                  </p>
                </div>
              </div>
            </>
          )}
          {step === 4 && (
            <div className="success-state">
              <div className="success-icon">
                <Check />
              </div>
              <span className="eyebrow">
                {completedBooking?.statusId === "pending-approval"
                  ? "Solicitação enviada"
                  : "Agendamento confirmado"}
              </span>
              <h2>
                {completedBooking?.statusId === "pending-approval"
                  ? "Agora é com a equipe administrativa."
                  : `Encontro marcado, ${data.name.split(" ")[0]}!`}
              </h2>
              <p>
                {completedBooking?.statusId === "pending-approval"
                  ? "A visita escolar foi registrada e ficará aguardando liberação. A escola receberá retorno pelo contato informado."
                  : "Sua confirmação foi registrada. No sistema completo, ela também chegaria por e-mail e WhatsApp."}
              </p>
              <div className="protocol-card">
                <small>Protocolo da visita</small>
                <strong>{protocol}</strong>
                <span>
                  {selectedType?.title} · {data.people}{" "}
                  {isSchoolVisit ? "alunos" : "pessoas"}
                </span>
                {completedBooking?.status && <span>{completedBooking.status}</span>}
                <span>
                  {new Date(`${data.date}T12:00:00`).toLocaleDateString("pt-BR")}{" "}
                  às {data.time}
                </span>
              </div>
              <Button onClick={onClose}>Concluir</Button>
            </div>
          )}
        </div>
        {step < 4 && (
          <div className="booking-modal__footer">
            <button
              className="back-button"
              onClick={() => (step === 1 ? onClose() : setStep(step - 1))}
            >
              <ArrowLeft /> {step === 1 ? "Cancelar" : "Voltar"}
            </button>
            <Button
              onClick={next}
              disabled={submitting}
              icon={submitting ? null : <ArrowRight />}
            >
              {step === 3
                ? submitting
                  ? "Confirmando..."
                  : "Confirmar agendamento"
                : "Continuar"}
            </Button>
          </div>
        )}
      </div>
    </div>
  );
}

function MetricCard({ icon, label, value, change, tone }) {
  return (
    <article className="metric-card">
      <div className={`metric-card__icon metric-card__icon--${tone}`}>{icon}</div>
      <div className="metric-card__top">
        <span>{label}</span>
        <CircleHelp />
      </div>
      <strong>{value}</strong>
      <small className={change.startsWith("+") ? "positive" : ""}>
        {change} <span>vs. mês anterior</span>
      </small>
    </article>
  );
}

function Dashboard({
  bookings,
  onUpdateBooking,
  onApproveSchoolVisit,
  onRejectSchoolVisit,
  onNavigate,
  onLogout,
  currentUser,
  backendOnline,
  dashboardData,
  auditLogs,
}) {
  const [period, setPeriod] = useState("Últimos 6 meses");
  const [query, setQuery] = useState("");
  const [status, setStatus] = useState("Todos");
  const [toast, setToast] = useState("");
  const [activeAdminSection, setActiveAdminSection] = useState("overview");
  const [selectedBooking, setSelectedBooking] = useState(null);
  const [calendarCursor, setCalendarCursor] = useState(() => {
    const now = new Date();
    return new Date(now.getFullYear(), now.getMonth(), 1);
  });
  const chartMonthly =
    dashboardData?.monthlyVisits?.map((item) => ({
      month: item.month,
      visitantes: item.visitors,
      agendamentos: item.bookings,
    })) || monthlyVisits;
  const chartAudience = dashboardData?.audience || audienceData;
  const chartTime =
    dashboardData?.timeSlots?.map((item) => ({
      time: item.time,
      visitas: item.visits,
    })) || timeData;
  const totals = dashboardData?.totals;
  const insight = dashboardData?.insight;
  const flowTotal = chartMonthly.reduce((sum, item) => sum + item.visitantes, 0);
  const pendingSchoolVisits =
    dashboardData?.pendingSchoolVisits ||
    bookings
      .filter((booking) => booking.statusId === "pending-approval")
      .map((booking) => ({
        protocol: booking.id,
        schoolName: booking.name,
        responsibleName: booking.schoolResponsibleName,
        email: booking.email,
        whatsApp: booking.phone,
        date: booking.date,
        time: booking.time,
        students: booking.studentsCount || booking.people,
      }));
  const alerts = dashboardData?.alerts || [];
  const statusClass = (booking) =>
    `status-pill status-pill--${(booking.statusId || booking.status || "")
      .toLowerCase()
      .replace(/[^a-z0-9-]/g, "-")}`;
  const canCancelBooking = (booking) =>
    !["completed", "cancelled", "rejected", "no-show"].includes(booking.statusId) &&
    !["Realizado", "Cancelado", "Recusado", "Não compareceu"].includes(booking.status);
  const filteredBookings = bookings.filter((booking) => {
    const matchesQuery = `${booking.name} ${booking.id} ${booking.type}`
      .toLowerCase()
      .includes(query.toLowerCase());
    const matchesStatus = status === "Todos" || booking.status === status;
    return matchesQuery && matchesStatus;
  });
  const bookingsByDate = useMemo(() => {
    return bookings.reduce((grouped, booking) => {
      const isoDate = toBookingIsoDate(booking);
      if (!isoDate) return grouped;

      grouped[isoDate] = grouped[isoDate] || [];
      grouped[isoDate].push(booking);
      return grouped;
    }, {});
  }, [bookings]);
  const calendarDays = useMemo(() => {
    const firstDay = new Date(calendarCursor.getFullYear(), calendarCursor.getMonth(), 1);
    const lastDay = new Date(calendarCursor.getFullYear(), calendarCursor.getMonth() + 1, 0);
    const leadingDays = firstDay.getDay();
    const totalCells = Math.ceil((leadingDays + lastDay.getDate()) / 7) * 7;

    return Array.from({ length: totalCells }, (_, index) => {
      const dayNumber = index - leadingDays + 1;
      if (dayNumber < 1 || dayNumber > lastDay.getDate()) {
        return null;
      }

      const date = new Date(calendarCursor.getFullYear(), calendarCursor.getMonth(), dayNumber);
      const isoDate = formatIsoDate(date);
      const dayBookings = bookingsByDate[isoDate] || [];

      return {
        date,
        dayNumber,
        isoDate,
        bookings: dayBookings,
        people: dayBookings.reduce((sum, booking) => sum + (Number(booking.people) || 0), 0),
      };
    });
  }, [bookingsByDate, calendarCursor]);
  const calendarMonthLabel = calendarCursor.toLocaleDateString("pt-BR", {
    month: "long",
    year: "numeric",
  });
  const calendarMonthBookings = calendarDays
    .filter(Boolean)
    .flatMap((day) => day.bookings);
  const goToCalendarMonth = (offset) => {
    setCalendarCursor((current) => new Date(current.getFullYear(), current.getMonth() + offset, 1));
  };
  const completedCount = bookings.filter((booking) => booking.status === "Realizado").length;
  const schoolBookings = bookings.filter((booking) => booking.typeId === "escolar");
  const adminSections = [
    {
      id: "overview",
      label: "Visão geral",
      icon: <LayoutDashboard />,
      title: "Visão geral da operação",
      description: "Indicadores consolidados, fluxo de visitantes, ocupação e alertas para decisão rápida.",
      stats: [
        ["Visitantes", totals?.visitorsThisMonth?.toLocaleString("pt-BR") || "—"],
        ["Agendamentos", bookings.length.toString()],
        ["Pendências", pendingSchoolVisits.length.toString()],
      ],
    },
    {
      id: "bookings",
      label: "Agendamentos",
      icon: <CalendarDays />,
      count: bookings.length,
      title: "Agenda de visitas",
      description: "Busca, filtros, check-in, exportação e acompanhamento de todos os protocolos.",
      stats: [
        ["Total", bookings.length.toString()],
        ["Confirmados", bookings.filter((booking) => booking.status === "Confirmado").length.toString()],
        ["Realizados", completedCount.toString()],
      ],
    },
    {
      id: "audience",
      label: "Público",
      icon: <Users />,
      title: "Perfil do público",
      description: "Distribuição entre famílias, escolas, turistas e outros grupos atendidos no período.",
      stats: chartAudience.map((item) => [item.name, `${item.value}%`]),
    },
    {
      id: "schools",
      label: "Escolas",
      icon: <GraduationCap />,
      title: "Liberação escolar",
      description: "Fila de solicitações escolares. Só a escola precisa de aprovação administrativa antes da confirmação.",
      stats: [
        ["Solicitações", schoolBookings.length.toString()],
        ["Pendentes", pendingSchoolVisits.length.toString()],
        ["Alunos", (totals?.studentsServedThisMonth || 0).toLocaleString("pt-BR")],
      ],
    },
    {
      id: "activities",
      label: "Atividades",
      icon: <Activity />,
      title: "Atividades e experiências",
      description: "Resumo das trilhas, visitas guiadas, oficinas e horários com maior demanda.",
      stats: [
        ["Programação", events.length.toString()],
        ["Horários medidos", chartTime.length.toString()],
        ["Pico", [...chartTime].sort((a, b) => b.visitas - a.visitas)[0]?.time || "—"],
      ],
    },
    {
      id: "reports",
      label: "Relatórios",
      icon: <BarChart3 />,
      title: "Relatórios e auditoria",
      description: "Exportação CSV, logs de auditoria, indicadores e material de prestação de contas.",
      stats: [
        ["Logs recentes", (auditLogs || []).length.toString()],
        ["CSV", "ativo"],
        ["Backend", backendOnline ? "online" : "demo"],
      ],
    },
    {
      id: "settings",
      label: "Configurações",
      icon: <Settings />,
      title: "Configurações",
      description: "Parâmetros operacionais, usuários administrativos, segurança JWT e políticas de visita.",
      stats: [
        ["Perfil", currentUser?.role || "Admin"],
        ["JWT", "ativo"],
        ["Refresh", "ativo"],
      ],
    },
    {
      id: "help",
      label: "Ajuda",
      icon: <CircleHelp />,
      title: "Ajuda da gestão",
      description: "Guia rápido: escolas aguardam liberação; visitas comuns confirmam automaticamente; logs registram ações importantes.",
      stats: [
        ["Suporte", "ativo"],
        ["Docs", "README"],
        ["Swagger", "/swagger"],
      ],
    },
  ];
  const activeSection =
    adminSections.find((section) => section.id === activeAdminSection) ||
    adminSections[0];
  const openAdminSection = (id) => {
    const sectionTargetIds = {
      overview: "admin-selected-module",
      bookings: "admin-calendar",
      audience: "admin-audience",
      schools: "admin-schools",
      activities: "admin-activities",
      reports: "admin-reports",
      settings: "admin-selected-module",
      help: "admin-selected-module",
    };

    setActiveAdminSection(id);
    window.setTimeout(() => {
      const targetId = sectionTargetIds[id] || "admin-selected-module";
      const target = document.getElementById(targetId);

      if (!target) return;

      if (window.location.hash === `#${targetId}`) {
        window.history.replaceState(null, "", window.location.pathname + window.location.search);
      }

      window.location.hash = targetId;

      const top = target.getBoundingClientRect().top + window.scrollY - 18;
      window.scrollTo({ top: Math.max(top, 0), behavior: "smooth" });
    }, 30);
  };

  const announce = (message) => {
    setToast(message);
    window.setTimeout(() => setToast(""), 2600);
  };

  const rejectWithReason = async (protocol) => {
    const reason = window.prompt("Informe o motivo da recusa para a escola:");
    if (!reason) return false;
    await onRejectSchoolVisit(protocol, reason);
    const rejected = true;
    announce("Solicitação escolar recusada.");
    return rejected;
  };
  const cancelBooking = async (booking) => {
    const confirmed = window.confirm(
      `Cancelar o agendamento ${booking.id} de ${booking.name}?`,
    );

    if (!confirmed) return false;

    await onUpdateBooking(booking.id, "Cancelado");
    announce("Agendamento cancelado e registrado nos logs.");
    return true;
  };

  const exportCsv = () => {
    const header = "Protocolo,Visitante,Tipo,Data,Horário,Pessoas,Status,IpSolicitante";
    const rows = bookings.map((item) =>
      [
        item.id,
        `"${item.name}"`,
        `"${item.type}"`,
        item.date,
        item.time,
        item.people,
        item.status,
        item.requesterIpAddress || "",
      ].join(","),
    );
    const blob = new Blob([[header, ...rows].join("\n")], {
      type: "text/csv;charset=utf-8",
    });
    const url = URL.createObjectURL(blob);
    const anchor = document.createElement("a");
    anchor.href = url;
    anchor.download = "agendamentos-jardim-taua.csv";
    anchor.click();
    URL.revokeObjectURL(url);
    announce("Relatório exportado com sucesso.");
  };

  return (
    <div className="admin-shell">
      <aside className="admin-sidebar">
        <Logo inverse />
        <div className="admin-sidebar__label">GESTÃO</div>
        <nav>
          {adminSections.slice(0, 6).map((section) => (
            <button
              className={activeAdminSection === section.id ? "active" : ""}
              key={section.id}
              onClick={() => openAdminSection(section.id)}
            >
              {section.icon} {section.label}
              {section.count !== undefined && <span>{section.count}</span>}
            </button>
          ))}
        </nav>
        <div className="admin-sidebar__bottom">
          <button
            className={activeAdminSection === "settings" ? "active" : ""}
            onClick={() => openAdminSection("settings")}
          >
            <Settings /> Configurações
          </button>
          <button
            className={activeAdminSection === "help" ? "active" : ""}
            onClick={() => openAdminSection("help")}
          >
            <CircleHelp /> Ajuda
          </button>
          <button className="back-site" onClick={() => onNavigate("home")}>
            <ExternalLink /> Ver portal público
          </button>
          <div className="user-card">
            <span>AM</span>
            <div>
              <strong>Ana Martins</strong>
              <small>Gestora ambiental</small>
            </div>
            <ChevronDown />
          </div>
        </div>
      </aside>

      <main className="admin-main">
        <header className="admin-header">
          <div>
            <span className="mobile-admin-brand">
              <Logo compact />
            </span>
            <h1>Olá, Ana! 👋</h1>
            <p>
              {currentUser
                ? `${currentUser.displayName || currentUser.user?.displayName || "Gestão"} · ${
                    currentUser.role || currentUser.user?.role || "Admin"
                  }`
                : "Aqui está um resumo do Jardim hoje."}
            </p>
          </div>
          <div className="admin-header__actions">
            <div className="live-badge">
              <i /> {backendOnline ? "Dados do backend" : "Dados de demonstração"}
            </div>
            <button className="notification-button" onClick={onLogout} title="Sair">
              <LogOut />
            </button>
            <button className="notification-button">
              <Bell />
              <span>3</span>
            </button>
            <Button variant="dark" onClick={exportCsv} icon={<Download />}>
              Exportar relatório
            </Button>
          </div>
        </header>

        <section className="dashboard-card admin-tab-panel" id="admin-selected-module">
          <div className="admin-tab-panel__copy">
            <span className="eyebrow">Módulo selecionado</span>
            <h2>{activeSection.title}</h2>
            <p>{activeSection.description}</p>
          </div>
          <div className="admin-tab-panel__stats">
            {activeSection.stats.map(([label, value]) => (
              <div key={label}>
                <small>{label}</small>
                <strong>{value}</strong>
              </div>
            ))}
          </div>
        </section>

        <section className="metric-grid" id="admin-overview">
          <MetricCard
            icon={<Users />}
            label="Visitantes no mês"
            value={
              totals
                ? totals.visitorsThisMonth.toLocaleString("pt-BR")
                : "2.486"
            }
            change="+12,4%"
            tone="green"
          />
          <MetricCard
            icon={<CalendarDays />}
            label="Visitas agendadas"
            value={
              totals
                ? totals.scheduledVisitsThisMonth.toLocaleString("pt-BR")
                : "186"
            }
            change="+8,1%"
            tone="coral"
          />
          <MetricCard
            icon={<GraduationCap />}
            label="Alunos atendidos"
            value={
              totals
                ? totals.studentsServedThisMonth.toLocaleString("pt-BR")
                : "742"
            }
            change="+18,2%"
            tone="yellow"
          />
          <MetricCard
            icon={<Heart />}
            label="Satisfação média"
            value={
              totals
                ? Number(totals.averageSatisfaction).toLocaleString("pt-BR", {
                    minimumFractionDigits: 1,
                    maximumFractionDigits: 1,
                  })
                : "4,8"
            }
            change="+0,3"
            tone="blue"
          />
          <MetricCard
            icon={<ShieldCheck />}
            label="Escolas pendentes"
            value={(totals?.pendingSchoolApprovals || pendingSchoolVisits.length).toString()}
            change={pendingSchoolVisits.length ? "+atenção" : "0"}
            tone="coral"
          />
          <MetricCard
            icon={<TicketCheck />}
            label="Visitas realizadas"
            value={(totals?.completedVisitsThisMonth || 0).toLocaleString("pt-BR")}
            change="+operação"
            tone="green"
          />
          <MetricCard
            icon={<Activity />}
            label="Ocupação planejada"
            value={`${
              totals
                ? Number(totals.capacityUtilizationRate).toLocaleString("pt-BR", {
                    maximumFractionDigits: 1,
                  })
                : 0
            }%`}
            change="+controle"
            tone="yellow"
          />
          <MetricCard
            icon={<X />}
            label="Canceladas/recusadas"
            value={(totals?.cancelledVisitsThisMonth || 0).toLocaleString("pt-BR")}
            change="-monitorar"
            tone="blue"
          />
        </section>

        <section className="dashboard-grid">
          <article className="dashboard-card dashboard-card--visits">
            <div className="card-header">
              <div>
                <span>Fluxo de visitantes</span>
                <strong>{flowTotal.toLocaleString("pt-BR")}</strong>
                <small>
                  <i>+14,7%</i> no período
                </small>
              </div>
              <select value={period} onChange={(e) => setPeriod(e.target.value)}>
                <option>Últimos 6 meses</option>
                <option>Este ano</option>
                <option>Últimos 30 dias</option>
              </select>
            </div>
            <div className="chart-legend">
              <span>
                <i className="dot dot--green" /> Visitantes
              </span>
              <span>
                <i className="dot dot--coral" /> Agendamentos
              </span>
            </div>
            <div className="large-chart">
              <ResponsiveContainer width="100%" height="100%">
                <AreaChart data={chartMonthly}>
                  <defs>
                    <linearGradient id="visitGradient" x1="0" y1="0" x2="0" y2="1">
                      <stop offset="5%" stopColor="#0b9562" stopOpacity={0.25} />
                      <stop offset="95%" stopColor="#0b9562" stopOpacity={0} />
                    </linearGradient>
                  </defs>
                  <CartesianGrid vertical={false} stroke="#edf0ec" />
                  <XAxis dataKey="month" axisLine={false} tickLine={false} />
                  <YAxis axisLine={false} tickLine={false} width={38} />
                  <Tooltip
                    contentStyle={{
                      borderRadius: 12,
                      border: "none",
                      boxShadow: "0 12px 28px rgba(25,50,40,.12)",
                    }}
                  />
                  <Area
                    type="monotone"
                    dataKey="visitantes"
                    stroke="#0b9562"
                    strokeWidth={3}
                    fill="url(#visitGradient)"
                  />
                  <Area
                    type="monotone"
                    dataKey="agendamentos"
                    stroke="#ee5b4f"
                    strokeWidth={2}
                    fill="transparent"
                    strokeDasharray="5 5"
                  />
                </AreaChart>
              </ResponsiveContainer>
            </div>
          </article>

          <article className="dashboard-card dashboard-card--audience" id="admin-audience">
            <div className="card-title">
              <div>
                <strong>Perfil do público</strong>
                <span>Distribuição neste mês</span>
              </div>
              <button>•••</button>
            </div>
            <div className="pie-wrap">
              <ResponsiveContainer width="100%" height="100%">
                <PieChart>
                  <Pie
                    data={chartAudience}
                    dataKey="value"
                    innerRadius={56}
                    outerRadius={78}
                    paddingAngle={4}
                  >
                    {chartAudience.map((entry) => (
                      <Cell key={entry.name} fill={entry.color} />
                    ))}
                  </Pie>
                  <Tooltip />
                </PieChart>
              </ResponsiveContainer>
              <div className="pie-center">
                <strong>
                  {(totals?.visitorsThisMonth || 2486).toLocaleString("pt-BR")}
                </strong>
                <span>pessoas</span>
              </div>
            </div>
            <div className="audience-legend">
              {chartAudience.map((item) => (
                <div key={item.name}>
                  <span>
                    <i style={{ background: item.color }} />
                    {item.name}
                  </span>
                  <strong>{item.value}%</strong>
                </div>
              ))}
            </div>
          </article>

          <article className="dashboard-card dashboard-card--time" id="admin-activities">
            <div className="card-title">
              <div>
                <strong>Horários mais procurados</strong>
                <span>Média de visitas por faixa</span>
              </div>
              <button>•••</button>
            </div>
            <div className="small-chart">
              <ResponsiveContainer width="100%" height="100%">
                <BarChart data={chartTime}>
                  <CartesianGrid vertical={false} stroke="#edf0ec" />
                  <XAxis dataKey="time" axisLine={false} tickLine={false} />
                  <YAxis hide />
                  <Tooltip cursor={{ fill: "#f6f8f5" }} />
                  <Bar dataKey="visitas" radius={[7, 7, 0, 0]}>
                    {chartTime.map((entry, index) => (
                      <Cell
                        key={entry.time}
                        fill={index === 4 ? "#ee5b4f" : "#80c7a9"}
                      />
                    ))}
                  </Bar>
                </BarChart>
              </ResponsiveContainer>
            </div>
          </article>

          <article className="dashboard-card dashboard-card--insight">
            <div className="insight-icon">
              <Sparkles />
            </div>
            <div>
              <span>Insight da semana</span>
              <strong>
                {insight?.description ||
                  "As tardes de sábado estão com 92% de ocupação."}
              </strong>
              <p>
                {insight
                  ? "Use este dado para ajustar equipe, horários ou campanhas."
                  : "Considere abrir uma nova trilha guiada às 16h para atender a procura."}
              </p>
              <button>
                {insight?.actionLabel || "Planejar atividade"} <ArrowRight />
              </button>
            </div>
          </article>
        </section>

        <section className="admin-ops-grid">
          <article className="dashboard-card approval-card" id="admin-schools">
            <div className="card-title">
              <div>
                <strong>Liberação de visitas escolares</strong>
                <span>Somente escolas precisam de aprovação administrativa</span>
              </div>
              <span className="queue-count">{pendingSchoolVisits.length}</span>
            </div>
            <div className="approval-list">
              {pendingSchoolVisits.map((item) => (
                <div className="approval-item" key={item.protocol}>
                  <div>
                    <strong>{item.schoolName}</strong>
                    <span>
                      {item.students} alunos · {item.date} às {item.time}
                    </span>
                    <small>
                      {item.responsibleName || "Responsável não informado"} ·{" "}
                      {item.email} · {item.whatsApp}
                    </small>
                  </div>
                  <div className="approval-actions">
                    <button
                      className="approve-button"
                      onClick={async () => {
                        await onApproveSchoolVisit(item.protocol);
                        announce("Visita escolar liberada.");
                      }}
                    >
                      <Check /> Liberar
                    </button>
                    <button
                      className="reject-button"
                      onClick={() => rejectWithReason(item.protocol)}
                    >
                      <X /> Recusar
                    </button>
                  </div>
                </div>
              ))}
              {!pendingSchoolVisits.length && (
                <div className="empty-table">
                  Nenhuma escola aguardando liberação agora.
                </div>
              )}
            </div>
          </article>

          <article className="dashboard-card alerts-card">
            <div className="card-title">
              <div>
                <strong>Alertas operacionais</strong>
                <span>Leitura rápida para tomada de decisão</span>
              </div>
              <Bell />
            </div>
            <div className="alerts-list">
              {alerts.map((alert, index) => (
                <div className={`alert-item alert-item--${alert.severity}`} key={`${alert.title}-${index}`}>
                  <strong>{alert.title}</strong>
                  <p>{alert.description}</p>
                </div>
              ))}
            </div>
          </article>
        </section>

        <section className="dashboard-card admin-calendar-card" id="admin-calendar">
          <div className="bookings-header">
            <div>
              <strong>Calendário de agendamentos</strong>
              <span>
                Visualize rapidamente os dias do mês com visitas marcadas.
              </span>
            </div>
            <div className="calendar-controls">
              <button onClick={() => goToCalendarMonth(-1)} aria-label="Mês anterior">
                <ArrowLeft />
              </button>
              <strong>{calendarMonthLabel}</strong>
              <button onClick={() => goToCalendarMonth(1)} aria-label="Próximo mês">
                <ArrowRight />
              </button>
            </div>
          </div>
          <div className="calendar-summary">
            <span>{calendarMonthBookings.length} agendamento(s) no mês</span>
            <span>
              {calendarMonthBookings.reduce((sum, booking) => sum + (Number(booking.people) || 0), 0)} pessoa(s)/aluno(s)
            </span>
          </div>
          <div className="admin-calendar-grid">
            {["Dom", "Seg", "Ter", "Qua", "Qui", "Sex", "Sáb"].map((weekday) => (
              <strong className="calendar-weekday" key={weekday}>{weekday}</strong>
            ))}
            {calendarDays.map((day, index) => (
              <div
                className={`calendar-day ${day?.bookings.length ? "calendar-day--busy" : ""}`}
                key={day?.isoDate || `empty-${index}`}
              >
                {day && (
                  <>
                    <div className="calendar-day__number">{day.dayNumber}</div>
                    {day.bookings.length > 0 && (
                      <div className="calendar-day__content">
                        <strong>{day.bookings.length}</strong>
                        <span>{day.people} pessoas</span>
                        <small>{day.bookings[0].time}</small>
                      </div>
                    )}
                  </>
                )}
              </div>
            ))}
          </div>
        </section>

        <section className="dashboard-card bookings-card" id="admin-bookings">
          <div className="bookings-header">
            <div>
              <strong>Agendamentos recentes</strong>
              <span>Acompanhe e atualize as próximas visitas</span>
            </div>
            <div className="bookings-tools">
              <label className="search-field">
                <Search />
                <input
                  value={query}
                  onChange={(event) => setQuery(event.target.value)}
                  placeholder="Buscar visitante..."
                />
              </label>
              <select value={status} onChange={(e) => setStatus(e.target.value)}>
                <option>Todos</option>
                <option>Confirmado</option>
                <option>Aguardando liberação</option>
                <option>Realizado</option>
                <option>Cancelado</option>
                <option>Recusado</option>
              </select>
            </div>
          </div>
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Visitante / instituição</th>
                  <th>Experiência</th>
                  <th>Data e horário</th>
                  <th>Pessoas</th>
                  <th>Status</th>
                  <th aria-label="Ações" />
                </tr>
              </thead>
              <tbody>
                {filteredBookings.map((booking) => (
                  <tr key={booking.id}>
                    <td>
                      <span className="table-avatar">
                        {booking.name.slice(0, 2).toUpperCase()}
                      </span>
                      <div>
                        <strong>{booking.name}</strong>
                        <small>
                          {booking.id}
                          {booking.requesterIpAddress ? ` · IP ${booking.requesterIpAddress}` : ""}
                        </small>
                      </div>
                    </td>
                    <td>{booking.type}</td>
                    <td>
                      <strong>{booking.date}</strong>
                      <small>{booking.time}</small>
                    </td>
                    <td>{booking.people}</td>
                    <td>
                      <button
                        className={statusClass(booking)}
                        onClick={async () => {
                          if (booking.status === "Confirmado") {
                            await onUpdateBooking(booking.id, "Realizado");
                            announce("Check-in registrado.");
                          }
                        }}
                      >
                        {booking.status}
                      </button>
                    </td>
                    <td>
                      {(() => {
                        const canCancel = canCancelBooking(booking);

                        if (booking.statusId === "pending-approval") {
                          return (
                            <div className="row-action-group">
                              <button
                                className="row-action"
                                title="Ver detalhes"
                                onClick={() => setSelectedBooking(booking)}
                              >
                                <Eye />
                              </button>
                              <button
                                className="row-action row-action--approve"
                                title="Liberar visita escolar"
                                onClick={async () => {
                                  await onApproveSchoolVisit(booking.id);
                                  announce("Visita escolar liberada.");
                                }}
                              >
                                <Check />
                              </button>
                              <button
                                className="row-action row-action--reject"
                                title="Recusar visita escolar"
                                onClick={() => rejectWithReason(booking.id)}
                              >
                                <X />
                              </button>
                              {canCancel && (
                                <button
                                  className="row-action row-action--cancel"
                                  title="Cancelar agendamento"
                                  onClick={() => cancelBooking(booking)}
                                >
                                  Cancelar
                                </button>
                              )}
                            </div>
                          );
                        }

                        return (
                          <div className="row-action-group">
                            <button
                              className="row-action"
                              title="Ver detalhes"
                              onClick={() => setSelectedBooking(booking)}
                            >
                              <Eye />
                            </button>
                            {canCancel && (
                              <button
                                className="row-action row-action--cancel"
                                title="Cancelar agendamento"
                                onClick={() => cancelBooking(booking)}
                              >
                                Cancelar
                              </button>
                            )}
                          </div>
                        );
                      })()}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
            {!filteredBookings.length && (
              <div className="empty-table">Nenhum agendamento encontrado.</div>
            )}
          </div>
        </section>

        <section className="dashboard-card audit-card" id="admin-reports">
          <div className="bookings-header">
            <div>
              <strong>Logs de auditoria</strong>
              <span>Últimas ações relevantes registradas no banco</span>
            </div>
            <div className="live-badge">
              <i /> Auditoria ativa
            </div>
          </div>
          <div className="audit-list">
            {(auditLogs || []).map((log) => (
              <div className="audit-item" key={log.id}>
                <span>{log.action}</span>
                <strong>{log.entityType}{log.entityId ? ` · ${log.entityId}` : ""}</strong>
                <small>
                  {log.actorEmail || "público"} ·{" "}
                  {new Date(log.createdAtUtc).toLocaleString("pt-BR")}
                </small>
              </div>
            ))}
            {!(auditLogs || []).length && (
              <div className="empty-table">Nenhum log registrado ainda.</div>
            )}
          </div>
        </section>
      </main>
      {selectedBooking && (
        <div
          className="modal-backdrop modal-backdrop--admin"
          onMouseDown={(event) => {
            if (event.target === event.currentTarget) {
              setSelectedBooking(null);
            }
          }}
        >
          <section
            className="booking-detail-modal"
            role="dialog"
            aria-modal="true"
            aria-labelledby="booking-detail-title"
          >
            <header className="booking-detail-modal__header">
              <div>
                <span className="eyebrow">Detalhes do agendamento</span>
                <h2 id="booking-detail-title">{selectedBooking.name}</h2>
                <p>{selectedBooking.id}</p>
              </div>
              <button onClick={() => setSelectedBooking(null)} aria-label="Fechar detalhes">
                <X />
              </button>
            </header>

            <div className="booking-detail-status">
              <span className={statusClass(selectedBooking)}>{selectedBooking.status}</span>
              <small>{selectedBooking.approvalStatus || "Sem liberação especial"}</small>
            </div>

            <div className="booking-detail-grid">
              <article>
                <CalendarDays />
                <span>Data e horário</span>
                <strong>{selectedBooking.date} às {selectedBooking.time}</strong>
              </article>
              <article>
                <TicketCheck />
                <span>Experiência</span>
                <strong>{selectedBooking.type}</strong>
              </article>
              <article>
                <Users />
                <span>{selectedBooking.typeId === "escolar" ? "Alunos" : "Pessoas"}</span>
                <strong>{selectedBooking.studentsCount || selectedBooking.people}</strong>
              </article>
              <article>
                <Mail />
                <span>E-mail</span>
                <strong>{selectedBooking.email || "—"}</strong>
              </article>
              <article>
                <Phone />
                <span>WhatsApp</span>
                <strong>{selectedBooking.phone || "—"}</strong>
              </article>
              <article>
                <MapPin />
                <span>Cidade</span>
                <strong>{selectedBooking.city || "—"}</strong>
              </article>
              <article>
                <ShieldCheck />
                <span>IP da solicitação</span>
                <strong>{selectedBooking.requesterIpAddress || "—"}</strong>
              </article>
              <article>
                <Clock3 />
                <span>Criado em</span>
                <strong>
                  {selectedBooking.createdAtUtc
                    ? new Date(selectedBooking.createdAtUtc).toLocaleString("pt-BR")
                    : "—"}
                </strong>
              </article>
            </div>

            {selectedBooking.typeId === "escolar" && (
              <div className="booking-detail-note">
                <strong>Dados escolares</strong>
                <p>
                  Responsável: {selectedBooking.schoolResponsibleName || "não informado"}.
                  {" "}
                  A escola recebe e-mail quando a visita é liberada pelo administrativo.
                </p>
              </div>
            )}

            {selectedBooking.rejectionReason && (
              <div className="booking-detail-note booking-detail-note--danger">
                <strong>Motivo da recusa</strong>
                <p>{selectedBooking.rejectionReason}</p>
              </div>
            )}

            <footer className="booking-detail-actions">
              {selectedBooking.statusId === "pending-approval" && (
                <>
                  <button
                    className="approve-button"
                    onClick={async () => {
                      await onApproveSchoolVisit(selectedBooking.id);
                      setSelectedBooking(null);
                      announce("Visita escolar liberada.");
                    }}
                  >
                    <Check /> Liberar escola
                  </button>
                  <button
                    className="reject-button"
                    onClick={async () => {
                      if (await rejectWithReason(selectedBooking.id)) {
                        setSelectedBooking(null);
                      }
                    }}
                  >
                    <X /> Recusar
                  </button>
                </>
              )}
              {selectedBooking.statusId === "confirmed" && (
                <button
                  className="approve-button"
                  onClick={async () => {
                    await onUpdateBooking(selectedBooking.id, "Realizado");
                    setSelectedBooking(null);
                    announce("Check-in registrado.");
                  }}
                >
                  <CheckCircle2 /> Marcar como realizado
                </button>
              )}
              {canCancelBooking(selectedBooking) && (
                <button
                  className="reject-button"
                  onClick={async () => {
                    if (await cancelBooking(selectedBooking)) {
                      setSelectedBooking(null);
                    }
                  }}
                >
                  <X /> Cancelar agendamento
                </button>
              )}
              <button className="back-button" onClick={() => setSelectedBooking(null)}>
                Fechar
              </button>
            </footer>
          </section>
        </div>
      )}
      {toast && <div className="toast"><CheckCircle2 /> {toast}</div>}
    </div>
  );
}

function AdminLoginPage({ onNavigate, onLogin }) {
  const [email, setEmail] = useState("master@jardimtaua.local");
  const [password, setPassword] = useState("Master@Taua2026!");
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(false);

  const submit = async (event) => {
    event.preventDefault();
    setError("");
    setLoading(true);
    try {
      const session = await loginApi(email, password);
      onLogin(session);
    } catch (err) {
      setError(err?.message || "Não foi possível entrar.");
    } finally {
      setLoading(false);
    }
  };

  return (
    <main className="login-shell">
      <section className="login-card">
        <div className="login-card__brand">
          <Logo />
          <span className="eyebrow">Área administrativa segura</span>
          <h1>Entre para gerir o Jardim.</h1>
          <p>
            Acesso protegido por JWT. Use o administrador master ou o admin de
            visitas para liberar solicitações escolares.
          </p>
        </div>
        <form className="login-form" onSubmit={submit}>
          <label className="field">
            E-mail
            <div className="input-icon">
              <Mail />
              <input
                type="email"
                value={email}
                onChange={(event) => setEmail(event.target.value)}
                autoComplete="username"
              />
            </div>
          </label>
          <label className="field">
            Senha
            <div className="input-icon">
              <KeyRound />
              <input
                type="password"
                value={password}
                onChange={(event) => setPassword(event.target.value)}
                autoComplete="current-password"
              />
            </div>
          </label>
          {error && <span className="form-error">{error}</span>}
          <Button disabled={loading} icon={loading ? null : <Lock />}>
            {loading ? "Entrando..." : "Entrar com segurança"}
          </Button>
          <button
            type="button"
            className="back-button"
            onClick={() => onNavigate("home")}
          >
            <ArrowLeft /> Voltar ao portal
          </button>
          <div className="login-hint">
            <strong>Contas seedadas para demo</strong>
            <span>Master: master@jardimtaua.local</span>
            <span>Visitas: visitas@jardimtaua.local</span>
          </div>
        </form>
      </section>
    </main>
  );
}

function App() {
  const [page, setPage] = useState("home");
  const [bookingOpen, setBookingOpen] = useState(false);
  const [bookings, setBookings] = useState(getStoredBookings);
  const [backendOnline, setBackendOnline] = useState(false);
  const [dashboardData, setDashboardData] = useState(null);
  const [auditLogs, setAuditLogs] = useState([]);
  const [auth, setAuth] = useState(getAuthSession());

  useEffect(() => {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(bookings));
  }, [bookings]);

  const loadAdminData = async () => {
    try {
      const [remoteBookings, remoteDashboard, remoteLogs] = await Promise.all([
        fetchAdminBookings(),
        fetchDashboard(),
        fetchAuditLogs(),
      ]);

      setBookings(remoteBookings);
      setDashboardData(remoteDashboard);
      setAuditLogs(remoteLogs);
      setBackendOnline(true);
    } catch {
      setBackendOnline(false);
    }
  };

  useEffect(() => {
    if (auth) {
      loadAdminData();
    }
  }, [auth]);

  const navigate = (nextPage) => {
    setPage(nextPage);
    window.scrollTo({ top: 0, behavior: "smooth" });
  };

  const completeBooking = async (payload) => {
    const selected = visitTypes.find((type) => type.id === payload.visitType);
    const [, month, day] = payload.visitDate.split("-");
    const fallbackBooking = {
      id: `JZT-${day}${month}-${Math.floor(1000 + Math.random() * 9000)}`,
      name: payload.visitorName,
      type: selected?.title || "Visita",
      date: new Date(`${payload.visitDate}T12:00:00`).toLocaleDateString("pt-BR"),
      time: payload.startTime,
      people: payload.people,
      status:
        payload.visitType === "escolar" ? "Aguardando liberação" : "Confirmado",
      statusId:
        payload.visitType === "escolar" ? "pending-approval" : "confirmed",
      approvalStatus:
        payload.visitType === "escolar"
          ? "Aguardando liberação"
          : "Não exige liberação",
      approvalStatusId: payload.visitType === "escolar" ? "pending" : "not-required",
      schoolResponsibleName: payload.schoolResponsibleName,
      studentsCount: payload.visitType === "escolar" ? payload.people : null,
    };

    try {
      const booking = await createBookingApi(payload);
      setBookings((current) => [booking, ...current]);
      setBackendOnline(true);
      if (auth) loadAdminData();
      return booking;
    } catch (error) {
      if (error?.apiStatus) {
        throw error;
      }

      setBackendOnline(false);
      setBookings((current) => [fallbackBooking, ...current]);
      return fallbackBooking;
    }
  };

  const updateBooking = async (id, status) => {
    const statusIdMap = {
      Realizado: "completed",
      Cancelado: "cancelled",
      "NÃ£o compareceu": "no-show",
    };

    setBookings((current) =>
      current.map((booking) =>
        booking.id === id
          ? { ...booking, status, statusId: statusIdMap[status] || booking.statusId }
          : booking,
      ),
    );

    try {
      const updated = await updateBookingStatusApi(id, status);
      setBookings((current) =>
        current.map((booking) => (booking.id === id ? updated : booking)),
      );
      setBackendOnline(true);
      loadAdminData();
    } catch {
      setBackendOnline(false);
    }
  };

  const approveSchoolVisit = async (protocol) => {
    const updated = await approveSchoolVisitApi(protocol);
    setBookings((current) =>
      current.map((booking) => (booking.id === protocol ? updated : booking)),
    );
    await loadAdminData();
  };

  const rejectSchoolVisit = async (protocol, reason) => {
    const updated = await rejectSchoolVisitApi(protocol, reason);
    setBookings((current) =>
      current.map((booking) => (booking.id === protocol ? updated : booking)),
    );
    await loadAdminData();
  };

  const logoutAdmin = async () => {
    await logoutApi();
    setAuth(null);
    setDashboardData(null);
    setAuditLogs([]);
    navigate("home");
  };

  const content = useMemo(() => {
    if (page === "programacao")
      return <ProgrammingPage onOpenBooking={() => setBookingOpen(true)} />;
    if (page === "explorar")
      return <ExplorePage onOpenBooking={() => setBookingOpen(true)} />;
    if (page === "visita")
      return <VisitPage onOpenBooking={() => setBookingOpen(true)} />;
    return (
      <HomePage
        onOpenBooking={() => setBookingOpen(true)}
        onNavigate={navigate}
      />
    );
  }, [page]);

  if (page === "gestao") {
    if (!auth) {
      return <AdminLoginPage onNavigate={navigate} onLogin={setAuth} />;
    }

    return (
      <Dashboard
        bookings={bookings}
        onUpdateBooking={updateBooking}
        onApproveSchoolVisit={approveSchoolVisit}
        onRejectSchoolVisit={rejectSchoolVisit}
        onNavigate={navigate}
        onLogout={logoutAdmin}
        currentUser={auth.user}
        backendOnline={backendOnline}
        dashboardData={dashboardData}
        auditLogs={auditLogs}
      />
    );
  }

  return (
    <div className="site-shell">
      <PublicHeader
        page={page}
        onNavigate={navigate}
        onOpenBooking={() => setBookingOpen(true)}
      />
      {content}
      <PublicFooter onNavigate={navigate} />
      {bookingOpen && (
        <BookingModal
          onClose={() => setBookingOpen(false)}
          onComplete={completeBooking}
        />
      )}
    </div>
  );
}

export default App;
