export interface GlucoseEntry {
  id: string;
  value: number;
  valueMmol: number;
  date: string;
  trend: string;
  userId: string;
}

export interface Treatment {
  id: string;
  insulin: number | null;
  carbs: number | null;
  date: string;
  type: string;
  userId: string;
}

export interface DashboardDataDto {
  glucoseEntries: GlucoseEntry[];
  treatments: Treatment[];
}
