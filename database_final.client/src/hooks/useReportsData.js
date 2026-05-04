import { useCallback, useEffect, useState } from 'react';
import { apiFetch } from '../lib/apiClient';
import { addDays } from '../utils/date';

export function useReportsData({ session, weekStart }) {
    const [weeklyHours, setWeeklyHours] = useState([]);
    const [unscheduled, setUnscheduled] = useState([]);
    const [coverage, setCoverage] = useState([]);
    const [timeOffSummary, setTimeOffSummary] = useState([]);
    const [isLoading, setIsLoading] = useState(false);

    const fetchAll = useCallback(async () => {
        if (!session || !weekStart) return;

        const start = weekStart.toISOString();
        const end = addDays(weekStart, 7).toISOString();

        setIsLoading(true);
        try {
            const [hours, unsch, cov, summary] = await Promise.all([
                apiFetch(`/api/reports/weekly-hours?start=${start}&end=${end}`, {}, session),
                apiFetch(`/api/reports/unscheduled?from=${start}&to=${end}`, {}, session),
                apiFetch(`/api/reports/coverage?start=${start}&end=${end}`, {}, session),
                apiFetch('/api/reports/timeoff-summary', {}, session),
            ]);

            setWeeklyHours(hours ?? []);
            setUnscheduled(unsch ?? []);
            setCoverage(cov ?? []);
            setTimeOffSummary(summary ?? []);
        } catch {
            setWeeklyHours([]);
            setUnscheduled([]);
            setCoverage([]);
            setTimeOffSummary([]);
        } finally {
            setIsLoading(false);
        }
    }, [session, weekStart]);

    useEffect(() => {
        fetchAll();
    }, [fetchAll]);

    return { weeklyHours, unscheduled, coverage, timeOffSummary, isLoading };
}
