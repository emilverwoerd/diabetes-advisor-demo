<script setup lang="ts">
import { computed, onBeforeUnmount, ref } from 'vue';
import { Loader2, SendHorizonal, StopCircle } from 'lucide-vue-next';
import { askAdvisor } from '../lib/api';
import type { AgentType } from '../types/advisor';
import { agentOptions } from '../lib/api';

const query = ref('');
const agentType = ref<AgentType>('TreatmentOptimization');
const response = ref('');
const loading = ref(false);
const error = ref<string | null>(null);
const elapsedSeconds = ref(0);
let controller: AbortController | null = null;
let timer: number | null = null;

const elapsedLabel = computed(() => {
  if (!loading.value) return '';
  const minutes = Math.floor(elapsedSeconds.value / 60);
  const seconds = elapsedSeconds.value % 60;
  return minutes > 0 ? `${minutes}m ${seconds}s elapsed` : `${seconds}s elapsed`;
});

const startTimer = () => {
  elapsedSeconds.value = 0;
  timer = window.setInterval(() => {
    elapsedSeconds.value += 1;
  }, 1000);
};

const stopTimer = () => {
  if (timer) {
    clearInterval(timer);
    timer = null;
  }
};

const resetState = () => {
  response.value = '';
  error.value = null;
};

const submit = async () => {
  if (!query.value.trim()) {
    error.value = 'Please enter a question for the advisor.';
    return;
  }

  resetState();
  loading.value = true;
  controller = new AbortController();
  startTimer();

  try {
    const payload = { query: query.value.trim(), agentType: agentType.value };
    const result = await askAdvisor(payload, controller.signal);
    response.value = result.response.trim();
  } catch (err) {
    if (controller?.signal.aborted) {
      error.value = 'Request cancelled.';
    } else {
      error.value = err instanceof Error ? err.message : 'Advisor request failed.';
    }
  } finally {
    loading.value = false;
    stopTimer();
    controller = null;
  }
};

const cancel = () => {
  controller?.abort();
};

onBeforeUnmount(() => {
  controller?.abort();
  stopTimer();
});
</script>

<template>
  <section class="advisor">
    <header>
      <div>
        <p class="eyebrow">AI Advisor</p>
        <h2>Consult the Diabetes Advisor</h2>
        <p class="note">
          Responses can take up to five minutes. Keep this tab open until the advisor sends a reply.
        </p>
      </div>
    </header>

    <form class="form" @submit.prevent="submit">
      <label class="field">
        <span>Agent focus</span>
        <select v-model="agentType" :disabled="loading">
          <option v-for="option in agentOptions" :key="option.value" :value="option.value">
            {{ option.label }}
          </option>
        </select>
      </label>

      <label class="field">
        <span>Your question</span>
        <textarea
          v-model="query"
          rows="6"
          placeholder="Describe the situation or ask for guidance..."
          :disabled="loading"
        />
      </label>

      <div class="actions">
        <button type="submit" :disabled="loading">
          <SendHorizonal v-if="!loading" class="icon" />
          <Loader2 v-else class="icon spin" />
          <span>{{ loading ? 'Consulting advisor…' : 'Send to advisor' }}</span>
        </button>
        <button
          v-if="loading"
          type="button"
          class="secondary"
          @click="cancel"
        >
          <StopCircle class="icon" />
          Cancel
        </button>
        <p v-if="elapsedLabel" class="elapsed">{{ elapsedLabel }}</p>
      </div>
    </form>

    <p v-if="error" class="status status--error">{{ error }}</p>

    <article v-if="response" class="response">
      <h3>Advisor response</h3>
      <pre>{{ response }}</pre>
    </article>
  </section>
</template>

<style scoped>
.advisor {
  background: var(--color-panel-bg);
  border-radius: 1rem;
  padding: 1.5rem;
  box-shadow: 0 20px 35px var(--color-panel-shadow);
  display: flex;
  flex-direction: column;
  gap: 1.5rem;
  color: var(--color-text-primary);
}

header {
  display: flex;
  flex-direction: column;
  gap: 0.4rem;
}

h2 {
  margin: 0;
  font-size: 1.5rem;
  color: var(--color-text-primary);
}

.note {
  margin: 0;
  color: var(--color-text-secondary);
}

.form {
  display: flex;
  flex-direction: column;
  gap: 1rem;
}

.field {
  display: flex;
  flex-direction: column;
  gap: 0.45rem;
  font-size: 0.95rem;
  color: var(--color-text-secondary);
}

textarea,
select {
  width: 100%;
  border-radius: 0.75rem;
  border: 1px solid var(--color-border);
  padding: 0.75rem;
  font-size: 1rem;
  font-family: inherit;
  background: var(--color-panel-bg);
  color: var(--color-text-primary);
  transition: border-color 0.2s ease;
}

textarea:focus,
select:focus {
  outline: none;
  border-color: var(--color-button-bg);
}

textarea:disabled,
select:disabled {
  opacity: 0.7;
}

.actions {
  display: flex;
  flex-wrap: wrap;
  gap: 0.75rem;
  align-items: center;
}

button {
  display: inline-flex;
  align-items: center;
  gap: 0.45rem;
  border: none;
  border-radius: 0.9rem;
  padding: 0.65rem 1.4rem;
  font-weight: 600;
  cursor: pointer;
  background: var(--color-button-bg);
  color: var(--color-button-text);
}

button.secondary {
  background: var(--color-control-bg);
  color: var(--color-text-primary);
}

button:disabled {
  opacity: 0.65;
  cursor: not-allowed;
}

.icon {
  width: 18px;
  height: 18px;
}

.spin {
  animation: spin 1.25s linear infinite;
}

.elapsed {
  margin: 0;
  font-size: 0.9rem;
  color: var(--color-text-secondary);
}

.status {
  padding: 0.85rem 1rem;
  border-radius: 0.75rem;
  font-weight: 500;
}

.status--error {
  background: var(--color-status-error-bg);
  color: var(--color-status-error-text);
}

.response {
  border: 1px solid var(--color-border);
  border-radius: 1rem;
  padding: 1rem;
  background: var(--color-body-bg);
  color: var(--color-text-primary);
}

.response h3 {
  margin-top: 0;
}

.response pre {
  white-space: pre-wrap;
  margin: 0;
  font-family: 'Inter', system-ui, -apple-system, BlinkMacSystemFont, 'Segoe UI', sans-serif;
  color: var(--color-text-primary);
}

@keyframes spin {
  from {
    transform: rotate(0deg);
  }
  to {
    transform: rotate(360deg);
  }
}
</style>
