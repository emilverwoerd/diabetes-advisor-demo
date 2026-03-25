<script setup lang="ts">
import { computed } from 'vue';
import { Bar } from 'vue-chartjs';
import {
  Chart,
  CategoryScale,
  LinearScale,
  BarElement,
  Tooltip,
  Legend,
  TimeScale,
} from 'chart.js';
import 'chartjs-adapter-date-fns';
import type { Treatment } from '../types/dashboard';
import { format } from 'date-fns';

Chart.register(CategoryScale, LinearScale, BarElement, Tooltip, Legend, TimeScale);

const props = defineProps<{
  treatments: Treatment[];
  timeWindow?: { start: Date; end: Date };
}>();

const sortedTreatments = computed(() =>
  [...props.treatments].sort(
    (a, b) => new Date(a.date).getTime() - new Date(b.date).getTime(),
  ),
);

const groupByHour = (key: 'insulin' | 'carbs') => {
  const buckets = new Map<number, { total: number; count: number }>();
  sortedTreatments.value.forEach((treatment) => {
    const value = treatment[key];
    if (value === null || value === undefined) return;
    const date = new Date(treatment.date);
    const bucketKey = Date.UTC(
      date.getUTCFullYear(),
      date.getUTCMonth(),
      date.getUTCDate(),
      date.getUTCHours(),
    );
    const existing = buckets.get(bucketKey) ?? { total: 0, count: 0 };
    existing.total += value;
    existing.count += 1;
    buckets.set(bucketKey, existing);
  });
  return Array.from(buckets.entries())
    .sort((a, b) => a[0] - b[0])
    .map(([timestamp, { total, count }]) => ({
      x: new Date(timestamp),
      y: total,
      count,
    }));
};

const insulinPoints = computed(() => groupByHour('insulin'));
const carbPoints = computed(() => groupByHour('carbs'));

const chartData = computed(() => ({
  datasets: [
    {
      label: 'Insulin (u)',
      data: insulinPoints.value,
      backgroundColor: 'rgba(16, 185, 129, 0.7)',
      borderColor: '#059669',
      borderWidth: 1,
      borderRadius: 4,
      parsing: false,
      barThickness: 12,
      yAxisID: 'yInsulin',
    },
    {
      label: 'Carbs (g)',
      data: carbPoints.value,
      backgroundColor: 'rgba(249, 115, 22, 0.7)',
      borderColor: '#ea580c',
      borderWidth: 1,
      borderRadius: 4,
      parsing: false,
      barThickness: 12,
      yAxisID: 'yCarbs',
    },
  ],
}));

const chartOptions = computed(() => ({
  responsive: true,
  maintainAspectRatio: false,
  plugins: {
    legend: {
      position: 'bottom' as const,
    },
    tooltip: {
      callbacks: {
        label: (context: any) => {
          const count = context.raw?.count ?? 0;
          const timestamp = context.raw?.x ? new Date(context.raw.x) : new Date(context.parsed.x);
          const formattedDate = format(timestamp, 'MMM d HH:mm');
          return `${context.dataset.label}: ${context.parsed.y} (from ${count} entries @ ${formattedDate})`;
        },
      },
    },
  },
  scales: {
    x: {
      stacked: false,
      type: 'time' as const,
      time: {
        tooltipFormat: 'MMM d, HH:mm',
        displayFormats: {
          hour: 'HH:mm',
        },
      },
      min: props.timeWindow ? props.timeWindow.start.getTime() : undefined,
      max: props.timeWindow ? props.timeWindow.end.getTime() : undefined,
      ticks: {
        maxTicksLimit: 6,
      },
      grid: {
        display: false,
      },
    },
    yInsulin: {
      beginAtZero: true,
      position: 'left' as const,
      title: {
        display: true,
        text: 'Insulin (u)',
      },
    },
    yCarbs: {
      beginAtZero: true,
      position: 'right' as const,
      grid: {
        drawOnChartArea: false,
      },
      title: {
        display: true,
        text: 'Carbs (g)',
      },
    },
  },
}));
</script>

<template>
  <div class="chart-wrapper">
    <Bar :data="chartData" :options="chartOptions" />
  </div>
</template>

<style scoped>
.chart-wrapper {
  width: 100%;
  height: 300px;
}
</style>
