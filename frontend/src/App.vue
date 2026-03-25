<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue';
import { Activity, Droplet, Syringe, Moon, Sun } from 'lucide-vue-next';
import GlucoseChart from './components/GlucoseChart.vue';
import TreatmentChart from './components/TreatmentChart.vue';
import AdvisorPanel from './components/AdvisorPanel.vue';
import { getDashboardData } from './lib/api';
import type { DashboardDataDto, GlucoseEntry } from './types/dashboard';
import { mockDashboardData } from './mock/dashboard';

type DataSource = 'api' | 'mock';
type ViewMode = 'dashboard' | 'advisor';
type GlucoseUnit = 'mgdl' | 'mmol';
type GlucoseRange = 'day' | 'week';
type Theme = 'light' | 'dark';

const defaultSource = (import.meta.env.VITE_DASHBOARD_SOURCE ?? 'api').toLowerCase() === 'mock' ? 'mock' : 'api';
const defaultUserId = import.meta.env.VITE_DEFAULT_USER_ID ?? 'default-user';
const THEME_STORAGE_KEY = 'dashboard-theme';

const dataSource = ref<DataSource>(defaultSource);
const activeView = ref<ViewMode>('dashboard');
const glucoseUnit = ref<GlucoseUnit>('mmol');
const glucoseRange = ref<GlucoseRange>('day');
const glucoseRangeOffset = ref(0);
const theme = ref<Theme>('light');
const dashboardData = ref<DashboardDataDto | null>(null);
const loading = ref(false);
const error = ref<string | null>(null);

const dataSourceOptions: Array<{ label: string; value: DataSource }> = [
  { label: 'Live API', value: 'api' },
  { label: 'Mock Data', value: 'mock' },
];

const glucoseUnitOptions: Array<{ label: string; value: GlucoseUnit }> = [
  { label: 'mg/dL', value: 'mgdl' },
  { label: 'mmol/L', value: 'mmol' },
];

const glucoseRangeOptions: Array<{ label: string; value: GlucoseRange }> = [
  { label: 'Day', value: 'day' },
  { label: 'Week', value: 'week' },
];

const glucoseRangeDurations: Record<GlucoseRange, number> = {
  day: 24 * 60 * 60 * 1000,
  week: 7 * 24 * 60 * 60 * 1000,
};

const timeFormatter = new Intl.DateTimeFormat('en-US', {
  hour: 'numeric',
  minute: 'numeric',
});

const rangeFormatter = new Intl.DateTimeFormat('en-US', {
  month: 'short',
  day: 'numeric',
  hour: 'numeric',
  minute: 'numeric',
});

const formatTimestamp = (value: string | Date) => rangeFormatter.format(new Date(value));
const formatTime = (value: string | Date) => timeFormatter.format(new Date(value));

const setMockData = async () => {
  await new Promise((resolve) => setTimeout(resolve, 250));
  dashboardData.value = JSON.parse(JSON.stringify(mockDashboardData));
};

const loadData = async () => {
  loading.value = true;
  error.value = null;
  try {
    if (dataSource.value === 'mock') {
      await setMockData();
    } else {
      dashboardData.value = await getDashboardData(defaultUserId);
    }
  } catch (err) {
    error.value = err instanceof Error ? err.message : 'Unable to load dashboard data.';
  } finally {
    loading.value = false;
  }
};

onMounted(loadData);
watch(dataSource, () => {
  loadData();
});

const applyTheme = (value: Theme) => {
  if (typeof document !== 'undefined') {
    document.documentElement.setAttribute('data-theme', value);
  }
  if (typeof window !== 'undefined') {
    localStorage.setItem(THEME_STORAGE_KEY, value);
  }
};

onMounted(() => {
  if (typeof window === 'undefined') return;
  const stored = localStorage.getItem(THEME_STORAGE_KEY) as Theme | null;
  if (stored === 'light' || stored === 'dark') {
    theme.value = stored;
  }
  applyTheme(theme.value);
});

watch(theme, (value) => {
  applyTheme(value);
});

const isDarkTheme = computed(() => theme.value === 'dark');
const themeIcon = computed(() => (isDarkTheme.value ? Sun : Moon));
const themeLabel = computed(() => (isDarkTheme.value ? 'Switch to light theme' : 'Switch to dark theme'));
const toggleTheme = () => {
  theme.value = isDarkTheme.value ? 'light' : 'dark';
};

watch(glucoseRange, () => {
  glucoseRangeOffset.value = 0;
});

watch(
  () => dashboardData.value?.glucoseEntries,
  () => {
    glucoseRangeOffset.value = 0;
  },
);

const glucoseWindow = computed(() => {
  const duration = glucoseRangeDurations[glucoseRange.value];
  const offsetMs = duration * glucoseRangeOffset.value;
  const windowEnd = new Date(Date.now() - offsetMs);
  const windowStart = new Date(windowEnd.getTime() - duration);
  return { start: windowStart, end: windowEnd };
});

const glucoseWindowLabel = computed(() => {
  const { start, end } = glucoseWindow.value;
  return `${formatTimestamp(start)} – ${formatTimestamp(end)}`;
});

const filteredGlucoseEntries = computed(() => {
  if (!dashboardData.value?.glucoseEntries.length) return [];
  const { start, end } = glucoseWindow.value;
  return dashboardData.value.glucoseEntries
    .filter((entry) => {
      const date = new Date(entry.date);
      return date >= start && date <= end;
    })
    .sort((a, b) => new Date(a.date).getTime() - new Date(b.date).getTime());
});

const filteredTreatments = computed(() => {
  if (!dashboardData.value?.treatments.length) return [];
  const { start, end } = glucoseWindow.value;
  return dashboardData.value.treatments
    .filter((treatment) => {
      const date = new Date(treatment.date);
      return date >= start && date <= end;
    })
    .sort((a, b) => new Date(a.date).getTime() - new Date(b.date).getTime());
});

const hasWindowData = computed(() => filteredGlucoseEntries.value.length > 0);
const hasWindowTreatments = computed(() => filteredTreatments.value.length > 0);
const windowRecentTreatments = computed(() => filteredTreatments.value.slice().reverse());
const windowGlucoseCount = computed(() => filteredGlucoseEntries.value.length);

const earliestGlucoseDate = computed(() => {
  if (!dashboardData.value?.glucoseEntries.length) return null;
  return dashboardData.value.glucoseEntries.reduce((earliest, entry) => {
    const date = new Date(entry.date);
    return date < earliest ? date : earliest;
  }, new Date(dashboardData.value.glucoseEntries[0].date));
});

const canStepBack = computed(() => {
  if (!earliestGlucoseDate.value) return false;
  return earliestGlucoseDate.value < glucoseWindow.value.start;
});

const canStepForward = computed(() => glucoseRangeOffset.value > 0);

const stepGlucoseWindow = (direction: 'back' | 'forward') => {
  if (direction === 'back' && canStepBack.value) {
    glucoseRangeOffset.value += 1;
  } else if (direction === 'forward' && canStepForward.value) {
    glucoseRangeOffset.value -= 1;
  }
};

const glucoseUnitLabel = computed(() => (glucoseUnit.value === 'mgdl' ? 'mg/dL' : 'mmol/L'));

const getEntryValue = (entry: GlucoseEntry) =>
  glucoseUnit.value === 'mgdl' ? entry.value : entry.valueMmol ?? entry.value / 18;

const formatGlucoseValue = (value: number | null) => {
  if (value === null) return '—';
  return glucoseUnit.value === 'mgdl' ? Math.round(value).toString() : value.toFixed(1);
};

const latestReading = computed(() => {
  if (!dashboardData.value?.glucoseEntries.length) return null;
  return dashboardData.value.glucoseEntries.reduce((latest, entry) =>
    new Date(entry.date) > new Date(latest.date) ? entry : latest,
  );
});

const latestGlucoseValue = computed(() => (latestReading.value ? getEntryValue(latestReading.value) : null));

const averageGlucose = computed(() => {
  if (!filteredGlucoseEntries.value.length) return null;
  const total = filteredGlucoseEntries.value.reduce((sum, entry) => sum + getEntryValue(entry), 0);
  return total / filteredGlucoseEntries.value.length;
});

const totalInsulin = computed(() =>
  filteredTreatments.value.reduce((sum, treatment) => sum + (treatment.insulin ?? 0), 0),
);

const totalCarbs = computed(() =>
  filteredTreatments.value.reduce((sum, treatment) => sum + (treatment.carbs ?? 0), 0),
);

const timeRangeLabel = computed(() => {
  if (!dashboardData.value?.glucoseEntries.length) return 'No glucose readings yet';
  const sorted = [...dashboardData.value.glucoseEntries].sort(
    (a, b) => new Date(a.date).getTime() - new Date(b.date).getTime(),
  );
  const first = sorted[0];
  const last = sorted[sorted.length - 1];
  if (!first || !last) {
    return 'No glucose readings yet';
  }
  return `${formatTimestamp(first.date)} – ${formatTimestamp(last.date)}`;
});

const dataSourceBadgeClass = computed(() =>
  dataSource.value === 'mock' ? 'badge badge--warning' : 'badge badge--success',
);


const viewOptions: Array<{ label: string; value: ViewMode }> = [
  { label: 'Dashboard', value: 'dashboard' },
  { label: 'Advisor', value: 'advisor' },
];
</script>

<template>
  <div class="page">
    <header class="header">
      <div>
        <p class="eyebrow">Diabetes Advisor</p>
        <div class="title-row">
          <h1>{{ activeView === 'dashboard' ? 'Dashboard' : 'Advisor' }}</h1>
          <span v-if="activeView === 'dashboard'" :class="dataSourceBadgeClass">
            {{ dataSource === 'mock' ? 'Mock data' : 'Live API' }}
          </span>
        </div>
        <p class="subheading" v-if="activeView === 'dashboard'">{{ timeRangeLabel }}</p>
        <p class="subheading" v-else>Ask AI-powered questions about treatments or glucose trends.</p>
      </div>
      <div class="header-actions">
        <div class="view-toggle">
          <button
            v-for="option in viewOptions"
            :key="option.value"
            type="button"
            :class="['view-btn', { active: activeView === option.value }]"
            @click="activeView = option.value"
          >
            {{ option.label }}
          </button>
        </div>
        <template v-if="activeView === 'dashboard'">
          <label class="field">
            <span>Data source</span>
            <select v-model="dataSource">
              <option v-for="option in dataSourceOptions" :key="option.value" :value="option.value">
                {{ option.label }}
              </option>
            </select>
          </label>
          <label class="field">
            <span>Glucose unit</span>
            <select v-model="glucoseUnit">
              <option v-for="option in glucoseUnitOptions" :key="option.value" :value="option.value">
                {{ option.label }}
              </option>
            </select>
          </label>
          <button type="button" @click="loadData" :disabled="loading">
            {{ loading ? 'Loading…' : 'Refresh' }}
          </button>
        </template>
      </div>
    </header>

    <section v-if="activeView === 'dashboard'">
      <section v-if="error" class="status status--error">
        {{ error }}
      </section>

      <section v-else-if="loading && !dashboardData" class="status status--loading">
        Loading dashboard…
      </section>

      <template v-else>
        <section v-if="dashboardData" class="stats-grid">
          <article class="stat-card">
            <Activity class="stat-icon" aria-hidden="true" />
            <div>
              <p class="label">Latest glucose</p>
              <p class="value">
                <span>{{ formatGlucoseValue(latestGlucoseValue) }}</span>
                <small>{{ glucoseUnitLabel }}</small>
              </p>
              <p class="muted" v-if="latestReading">{{ formatTime(latestReading.date) }}</p>
            </div>
          </article>
          <article class="stat-card">
            <Droplet class="stat-icon" aria-hidden="true" />
            <div>
              <p class="label">Average</p>
              <p class="value">
                <span>{{ formatGlucoseValue(averageGlucose) }}</span>
                <small>{{ glucoseUnitLabel }}</small>
              </p>
              <p class="muted">
                {{ windowGlucoseCount ? `Across ${windowGlucoseCount} readings in range` : 'No readings in this range yet' }}
              </p>
            </div>
          </article>
          <article class="stat-card">
            <Syringe class="stat-icon" aria-hidden="true" />
            <div>
              <p class="label">Insulin</p>
              <p class="value">
                <span>{{ totalInsulin.toFixed(1) }}</span>
                <small>units</small>
              </p>
              <p class="muted">Carbs: {{ totalCarbs.toFixed(0) }} g</p>
            </div>
          </article>
        </section>

        <section v-if="dashboardData" class="charts-grid">
          <article class="panel">
            <header>
              <div>
                <h2>Glucose trend</h2>
                <p class="muted window-label">{{ glucoseWindowLabel }}</p>
              </div>
              <div class="glucose-controls">
                <div class="range-toggle">
                  <button
                    v-for="option in glucoseRangeOptions"
                    :key="option.value"
                    type="button"
                    :class="['range-btn', { active: glucoseRange === option.value }]"
                    @click="glucoseRange = option.value"
                  >
                    {{ option.label }}
                  </button>
                </div>
                <div class="nav-buttons">
                  <button type="button" class="nav-btn" @click="stepGlucoseWindow('back')" :disabled="!canStepBack">
                    ‹ Back
                  </button>
                  <button type="button" class="nav-btn" @click="stepGlucoseWindow('forward')" :disabled="!canStepForward">
                    Forward ›
                  </button>
                </div>
              </div>
            </header>
            <GlucoseChart
              v-if="hasWindowData"
              :entries="filteredGlucoseEntries"
              :unit="glucoseUnit"
              :time-window="glucoseWindow"
            />
            <p v-else class="window-empty">No glucose data in this range yet.</p>
          </article>
          <article class="panel">
            <header>
              <div>
                <h2>Treatments</h2>
                <p class="muted window-label">{{ glucoseWindowLabel }}</p>
              </div>
            </header>
            <TreatmentChart
              v-if="hasWindowTreatments"
              :treatments="filteredTreatments"
              :time-window="glucoseWindow"
            />
            <p v-else class="window-empty">No treatments in this range yet.</p>
          </article>
        </section>

        <section v-if="hasWindowTreatments" class="panel">
          <header>
            <div>
              <h2>Recent treatments</h2>
              <p class="muted window-label">{{ glucoseWindowLabel }}</p>
            </div>
          </header>
          <ul class="treatment-list">
            <li v-for="treatment in windowRecentTreatments" :key="treatment.id">
              <div>
                <p class="label">{{ treatment.type }}</p>
                <p class="muted">{{ formatTimestamp(treatment.date) }}</p>
              </div>
              <div class="pill-group">
                <span v-if="treatment.insulin" class="pill">{{ treatment.insulin }} u</span>
                <span v-if="treatment.carbs" class="pill pill--accent">{{ treatment.carbs }} g</span>
              </div>
            </li>
          </ul>
        </section>

        <section v-else-if="!loading" class="status status--empty">
          No treatments in this range yet.
        </section>
      </template>
    </section>

    <section v-else>
      <AdvisorPanel />
    </section>
  </div>
  <button
    class="theme-toggle"
    type="button"
    :aria-label="themeLabel"
    :title="themeLabel"
    @click="toggleTheme"
  >
    <component :is="themeIcon" class="theme-toggle__icon" aria-hidden="true" />
  </button>
</template>

<style scoped>
.page {
  display: flex;
  flex-direction: column;
  gap: 1.5rem;
  background: var(--color-page-bg);
  color: var(--color-text-primary);
}

.header {
  display: flex;
  flex-wrap: wrap;
  justify-content: space-between;
  gap: 1rem;
  align-items: flex-end;
}

.eyebrow {
  font-size: 0.85rem;
  text-transform: uppercase;
  letter-spacing: 0.08em;
  color: var(--color-text-muted);
  margin-bottom: 0.35rem;
}

.title-row {
  display: flex;
  gap: 0.75rem;
  align-items: center;
}

.subheading {
  color: var(--color-text-secondary);
  margin: 0;
}

.header-actions {
  display: flex;
  gap: 0.75rem;
  align-items: flex-end;
}

.view-toggle {
  display: inline-flex;
  background: var(--color-control-bg);
  border-radius: 999px;
  padding: 0.2rem;
  gap: 0.2rem;
}

.view-btn {
  border: none;
  background: transparent;
  color: var(--color-text-primary);
  padding: 0.35rem 0.85rem;
  border-radius: 999px;
  font-weight: 600;
  cursor: pointer;
}

.view-btn.active {
  background: var(--color-chip-active-bg);
  color: var(--color-chip-active-text);
}

.field {
  display: flex;
  flex-direction: column;
  font-size: 0.85rem;
  color: var(--color-text-secondary);
  gap: 0.35rem;
}

.field select {
  padding: 0.35rem 0.5rem;
  border-radius: 0.5rem;
  border: 1px solid var(--color-border);
  background: var(--color-panel-bg);
  color: var(--color-text-primary);
}

button {
  border-radius: 0.75rem;
  border: none;
  background: var(--color-button-bg);
  color: var(--color-button-text);
  font-weight: 600;
  padding: 0.6rem 1.25rem;
  cursor: pointer;
}

button:disabled {
  opacity: 0.6;
  cursor: not-allowed;
}

.badge {
  padding: 0.25rem 0.75rem;
  border-radius: 999px;
  font-size: 0.85rem;
  font-weight: 600;
}

.badge--success {
  background: var(--color-badge-success-bg);
  color: var(--color-badge-success-text);
}

.badge--warning {
  background: var(--color-badge-warning-bg);
  color: var(--color-badge-warning-text);
}

.stats-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(220px, 1fr));
  gap: 1.5rem;
  margin-bottom: 1.5rem;
}

.stat-card {
  background: var(--color-panel-bg);
  border-radius: 1rem;
  padding: 1.25rem;
  display: flex;
  gap: 0.75rem;
  align-items: center;
  box-shadow: 0 10px 25px var(--color-panel-shadow);
}

.stat-icon {
  width: 32px;
  height: 32px;
  color: #2563eb;
}

.label {
  margin: 0;
  color: var(--color-text-secondary);
  font-size: 0.9rem;
}

.value {
  display: flex;
  gap: 0.4rem;
  align-items: baseline;
  font-size: 1.75rem;
  margin: 0.2rem 0;
}

.value span {
  font-weight: 700;
}

.value small {
  font-size: 0.85rem;
  color: var(--color-text-muted);
}

.muted {
  color: var(--color-text-muted);
  margin: 0;
  font-size: 0.85rem;
}

.charts-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(320px, 1fr));
  gap: 1.75rem;
  margin-bottom: 1.5rem;
}

.panel {
  background: var(--color-panel-bg);
  border-radius: 1rem;
  padding: 1rem;
  box-shadow: 0 10px 25px var(--color-panel-shadow);
}

.panel header {
  display: flex;
  justify-content: space-between;
  align-items: center;
  margin-bottom: 0.75rem;
}

.panel h2 {
  margin: 0;
  font-size: 1rem;
  color: var(--color-text-primary);
}

.glucose-controls {
  display: inline-flex;
  flex-wrap: wrap;
  gap: 0.5rem;
  align-items: center;
  justify-content: flex-end;
}

.range-toggle {
  display: inline-flex;
  background: var(--color-control-bg);
  border-radius: 999px;
  padding: 0.2rem;
  gap: 0.2rem;
}

.range-btn {
  border: none;
  background: transparent;
  color: var(--color-text-primary);
  padding: 0.3rem 0.75rem;
  border-radius: 999px;
  font-weight: 600;
  cursor: pointer;
}

.range-btn.active {
  background: var(--color-chip-active-bg);
  color: var(--color-chip-active-text);
}

.nav-buttons {
  display: inline-flex;
  gap: 0.35rem;
}

.nav-btn {
  border: none;
  background: var(--color-control-bg);
  color: var(--color-text-primary);
  padding: 0.3rem 0.85rem;
  border-radius: 0.6rem;
  font-weight: 600;
  cursor: pointer;
}

.nav-btn:disabled {
  opacity: 0.5;
  cursor: not-allowed;
}

.window-label {
  margin: 0.2rem 0 0;
  font-size: 0.85rem;
  color: var(--color-text-muted);
}

.window-empty {
  margin-top: 0.5rem;
  color: var(--color-window-empty-text);
  font-size: 0.95rem;
}

.treatment-list {
  list-style: none;
  padding: 0;
  margin: 0;
  display: flex;
  flex-direction: column;
  gap: 0.75rem;
}

.treatment-list li {
  display: flex;
  justify-content: space-between;
  align-items: center;
  padding: 0.5rem 0;
  border-bottom: 1px solid var(--color-border);
}

.pill-group {
  display: flex;
  gap: 0.5rem;
}

.pill {
  padding: 0.15rem 0.6rem;
  border-radius: 999px;
  background: #e0f2fe;
  color: #0369a1;
  font-size: 0.85rem;
}

.pill--accent {
  background: #fef3c7;
  color: #92400e;
}

.status {
  padding: 1rem 1.25rem;
  border-radius: 0.75rem;
  font-weight: 500;
}

.status--error {
  background: var(--color-status-error-bg);
  color: var(--color-status-error-text);
}

.status--loading {
  background: var(--color-status-loading-bg);
  color: var(--color-status-loading-text);
}

.status--empty {
  background: var(--color-status-empty-bg);
  color: var(--color-status-empty-text);
}

.theme-toggle {
  position: fixed;
  top: 1.5rem;
  right: calc(1.5rem + max((100vw - 1200px) / 2, 0px));
  width: 3rem;
  height: 3rem;
  border-radius: 999px;
  border: 1px solid var(--color-floating-border);
  background: var(--color-floating-bg);
  color: var(--color-floating-icon);
  display: inline-flex;
  align-items: center;
  justify-content: center;
  padding: 0;
  box-shadow: 0 18px 30px rgba(0, 0, 0, 0.15);
  z-index: 20;
}

.theme-toggle__icon {
  width: 1.5rem;
  height: 1.5rem;
}

.theme-toggle:focus-visible {
  outline: 2px solid var(--color-button-bg);
  outline-offset: 3px;
}

.theme-toggle:hover {
  opacity: 0.92;
}

.theme-toggle:active {
  transform: scale(0.96);
}

@media (max-width: 640px) {
  .header {
    flex-direction: column;
    align-items: flex-start;
  }

  .header-actions {
    width: 100%;
    flex-direction: column;
    align-items: stretch;
    gap: 0.5rem;
  }

  .glucose-controls {
    width: 100%;
    justify-content: space-between;
  }

  button {
    width: 100%;
  }

  .theme-toggle {
    right: 1rem;
    top: 1rem;
  }
}
</style>
