<script setup lang="ts">
import { computed } from 'vue';
import { Line } from 'vue-chartjs';
import {
  Chart,
  CategoryScale,
  LinearScale,
  PointElement,
  LineElement,
  Tooltip,
  Legend,
  TimeScale,
} from 'chart.js';
import 'chartjs-adapter-date-fns';
import type { GlucoseEntry } from '../types/dashboard';

Chart.register(CategoryScale, LinearScale, PointElement, LineElement, Tooltip, Legend, TimeScale);

const props = defineProps<{
  entries: GlucoseEntry[];
  unit: 'mgdl' | 'mmol';
  timeWindow?: { start: Date; end: Date };
}>();

const sortedEntries = computed(() =>
  [...props.entries].sort(
    (a, b) => new Date(a.date).getTime() - new Date(b.date).getTime(),
  ),
);

const unitLabel = computed(() => (props.unit === 'mgdl' ? 'mg/dL' : 'mmol/L'));

const getEntryValue = (entry: GlucoseEntry) =>
  props.unit === 'mgdl' ? entry.value : entry.valueMmol ?? entry.value / 18;

const BUCKET_INTERVAL_MS = 30 * 60 * 1000;

const bucketedPoints = computed(() => {
  const buckets = new Map<number, { total: number; count: number }>();
  sortedEntries.value.forEach((entry) => {
    const timestamp = new Date(entry.date).getTime();
    const bucketKey = Math.floor(timestamp / BUCKET_INTERVAL_MS) * BUCKET_INTERVAL_MS;
    const existing = buckets.get(bucketKey) ?? { total: 0, count: 0 };
    existing.total += getEntryValue(entry);
    existing.count += 1;
    buckets.set(bucketKey, existing);
  });
  return Array.from(buckets.entries())
    .sort((a, b) => a[0] - b[0])
    .map(([bucketTimestamp, { total, count }]) => ({
      timestamp: new Date(bucketTimestamp),
      value: total / count,
      count,
    }));
});

const chartData = computed(() => ({
  labels: bucketedPoints.value.map((bucket) => bucket.timestamp),
  datasets: [
    {
      label: `Glucose (${unitLabel.value})`,
      data: bucketedPoints.value.map((bucket) => bucket.value),
      tension: 0.35,
      borderColor: '#2563eb',
      backgroundColor: 'rgba(37, 99, 235, 0.2)',
      pointRadius: 3,
      pointBackgroundColor: '#1d4ed8',
      fill: true,
    },
  ],
}));

const chartOptions = computed(() => ({
  responsive: true,
  maintainAspectRatio: false,
  plugins: {
    legend: { display: false },
    tooltip: {
      callbacks: {
        label: (context: any) => {
          const value = typeof context.parsed.y === 'number' ? context.parsed.y : Number(context.parsed.y);
          const formatted = props.unit === 'mgdl' ? Math.round(value) : value.toFixed(1);
          const bucket = bucketedPoints.value[context.dataIndex];
          const countLabel = bucket?.count ? ` • Avg of ${bucket.count} point${bucket.count > 1 ? 's' : ''}` : '';
          return `Glucose: ${formatted} ${unitLabel.value}${countLabel}`;
        },
      },
    },
  },
  scales: {
    x: {
      type: 'time' as const,
      time: {
        tooltipFormat: 'MMM d, HH:mm',
        displayFormats: {
          hour: 'HH:mm',
        },
      },
      min: props.timeWindow ? props.timeWindow.start.getTime() : undefined,
      max: props.timeWindow ? props.timeWindow.end.getTime() : undefined,
      ticks: { maxTicksLimit: 8 },
      grid: { display: false },
    },
    y: {
      beginAtZero: false,
      suggestedMin: props.unit === 'mgdl' ? 70 : 3.9,
      suggestedMax: props.unit === 'mgdl' ? 180 : 10,
      ticks: {
        callback: (value: number | string) => `${value} ${unitLabel.value}`,
      },
    },
  },
}));
</script>

<template>
  <div class="chart-wrapper">
    <Line :data="chartData" :options="chartOptions" />
  </div>
</template>

<style scoped>
.chart-wrapper {
  width: 100%;
  height: 320px;
}
</style>
