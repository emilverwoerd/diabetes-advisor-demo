import type { DashboardDataDto } from '../types/dashboard';

const now = new Date();
const hoursAgo = (hours: number) => {
  const date = new Date(now);
  date.setHours(date.getHours() - hours);
  return date.toISOString();
};

export const mockDashboardData: DashboardDataDto = {
  glucoseEntries: [
    { id: 'g1', value: 140, valueMmol: 140 / 18, date: hoursAgo(6), trend: 'Flat', userId: 'mock-user' },
    { id: 'g2', value: 155, valueMmol: 155 / 18, date: hoursAgo(5), trend: 'FortyFiveUp', userId: 'mock-user' },
    { id: 'g3', value: 170, valueMmol: 170 / 18, date: hoursAgo(4), trend: 'FortyFiveUp', userId: 'mock-user' },
    { id: 'g4', value: 180, valueMmol: 180 / 18, date: hoursAgo(3), trend: 'Flat', userId: 'mock-user' },
    { id: 'g5', value: 165, valueMmol: 165 / 18, date: hoursAgo(2), trend: 'FortyFiveDown', userId: 'mock-user' },
    { id: 'g6', value: 150, valueMmol: 150 / 18, date: hoursAgo(1.5), trend: 'FortyFiveDown', userId: 'mock-user' },
    { id: 'g7', value: 135, valueMmol: 135 / 18, date: hoursAgo(1), trend: 'Flat', userId: 'mock-user' },
    { id: 'g8', value: 125, valueMmol: 125 / 18, date: hoursAgo(0.5), trend: 'Flat', userId: 'mock-user' },
  ],
  treatments: [
    { id: 't1', insulin: 4, carbs: null, date: hoursAgo(5.5), type: 'Correction Bolus', userId: 'mock-user' },
    { id: 't2', insulin: 6, carbs: 35, date: hoursAgo(3.5), type: 'Meal Bolus', userId: 'mock-user' },
    { id: 't3', insulin: 3, carbs: null, date: hoursAgo(2), type: 'Correction Bolus', userId: 'mock-user' },
    { id: 't4', insulin: null, carbs: 20, date: hoursAgo(1), type: 'Snack', userId: 'mock-user' },
  ],
};
