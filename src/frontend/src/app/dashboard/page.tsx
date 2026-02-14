'use client';

import { useEffect, useState } from 'react';
import { getUser, getPatients } from '@/lib/api';

export default function DashboardPage() {
  const [user, setUser] = useState<any>(null);
  const [stats, setStats] = useState({ totalPatients: 0 });

  useEffect(() => {
    setUser(getUser());
    loadStats();
  }, []);

  const loadStats = async () => {
    try {
      const patients = await getPatients();
      setStats({ totalPatients: patients.length });
    } catch {
      // Patient fetch may fail if this is the first load
    }
  };

  return (
    <div className="animate-fade-in">
      {/* Welcome section */}
      <div className="mb-8">
        <h1 className="text-3xl font-bold text-white mb-2">
          Welcome back, <span className="gradient-text">{user?.fullName || 'User'}</span>
        </h1>
        <p className="text-white/40">Here&#39;s an overview of your clinic today.</p>
      </div>

      {/* Stats Grid */}
      <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-6 mb-8">
        {/* Patients Card */}
        <div className="glass-card p-6">
          <div className="flex items-center justify-between mb-4">
            <div className="w-12 h-12 rounded-xl bg-gradient-to-br from-blue-500/20 to-cyan-500/20 flex items-center justify-center">
              <svg className="w-6 h-6 text-blue-400" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={1.5} d="M17 20h5v-2a3 3 0 00-5.356-1.857M17 20H7m10 0v-2c0-.656-.126-1.283-.356-1.857M7 20H2v-2a3 3 0 015.356-1.857M7 20v-2c0-.656.126-1.283.356-1.857m0 0a5.002 5.002 0 019.288 0M15 7a3 3 0 11-6 0 3 3 0 016 0z" />
              </svg>
            </div>
            <span className="badge badge-success">Active</span>
          </div>
          <p className="text-3xl font-bold text-white">{stats.totalPatients}</p>
          <p className="text-sm text-white/40 mt-1">Total Patients</p>
        </div>

        {/* Branches Card */}
        <div className="glass-card p-6">
          <div className="flex items-center justify-between mb-4">
            <div className="w-12 h-12 rounded-xl bg-gradient-to-br from-purple-500/20 to-pink-500/20 flex items-center justify-center">
              <svg className="w-6 h-6 text-purple-400" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={1.5} d="M19 21V5a2 2 0 00-2-2H7a2 2 0 00-2 2v16m14 0h2m-2 0h-5m-9 0H3m2 0h5M9 7h1m-1 4h1m4-4h1m-1 4h1m-5 10v-5a1 1 0 011-1h2a1 1 0 011 1v5m-4 0h4" />
              </svg>
            </div>
          </div>
          <p className="text-3xl font-bold text-white">2</p>
          <p className="text-sm text-white/40 mt-1">Active Branches</p>
        </div>

        {/* Role Card */}
        <div className="glass-card p-6">
          <div className="flex items-center justify-between mb-4">
            <div className="w-12 h-12 rounded-xl bg-gradient-to-br from-green-500/20 to-emerald-500/20 flex items-center justify-center">
              <svg className="w-6 h-6 text-green-400" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={1.5} d="M9 12l2 2 4-4m5.618-4.016A11.955 11.955 0 0112 2.944a11.955 11.955 0 01-8.618 3.04A12.02 12.02 0 003 9c0 5.591 3.824 10.29 9 11.622 5.176-1.332 9-6.03 9-11.622 0-1.042-.133-2.052-.382-3.016z" />
              </svg>
            </div>
          </div>
          <p className="text-3xl font-bold text-white">{user?.role || '-'}</p>
          <p className="text-sm text-white/40 mt-1">Your Role</p>
        </div>

        {/* System Status Card */}
        <div className="glass-card p-6">
          <div className="flex items-center justify-between mb-4">
            <div className="w-12 h-12 rounded-xl bg-gradient-to-br from-amber-500/20 to-orange-500/20 flex items-center justify-center">
              <svg className="w-6 h-6 text-amber-400" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={1.5} d="M13 10V3L4 14h7v7l9-11h-7z" />
              </svg>
            </div>
            <span className="badge badge-success">Online</span>
          </div>
          <p className="text-3xl font-bold text-white">✓</p>
          <p className="text-sm text-white/40 mt-1">System Status</p>
        </div>
      </div>

      {/* Quick Info */}
      <div className="glass-card p-6">
        <h2 className="text-lg font-semibold text-white mb-4">Quick Information</h2>
        <div className="grid grid-cols-1 md:grid-cols-2 gap-4 text-sm">
          <div className="flex items-center gap-3">
            <span className="text-white/40">Tenant:</span>
            <span className="text-white font-medium">Aura Clinic</span>
          </div>
          <div className="flex items-center gap-3">
            <span className="text-white/40">Logged in as:</span>
            <span className="text-white font-medium">{user?.username}</span>
          </div>
          <div className="flex items-center gap-3">
            <span className="text-white/40">Data Isolation:</span>
            <span className="badge badge-success">Tenant Scoped</span>
          </div>
          <div className="flex items-center gap-3">
            <span className="text-white/40">Cache:</span>
            <span className="badge badge-success">Redis Active</span>
          </div>
        </div>
      </div>
    </div>
  );
}
