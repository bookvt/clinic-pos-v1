'use client';

import { useEffect, useState } from 'react';
import { useRouter } from 'next/navigation';
import {
  UserDto,
  CreateUserRequest,
  getUsers,
  createUser,
  getUserRole,
} from '@/lib/api';

export default function UsersPage() {
  const router = useRouter();
  const [users, setUsers] = useState<UserDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [showCreateModal, setShowCreateModal] = useState(false);

  // Form State
  const [formData, setFormData] = useState<CreateUserRequest>({
    username: '',
    password: '',
    fullName: '',
    role: 1, // Default to User
    branchIds: [],
  });

  useEffect(() => {
    const role = getUserRole();
    if (role !== 'Admin') {
      router.push('/dashboard');
      return;
    }
    loadUsers();
  }, [router]);

  async function loadUsers() {
    try {
      const data = await getUsers();
      setUsers(data);
    } catch (err: any) {
      setError(err.message);
    } finally {
      setLoading(false);
    }
  }

  async function handleCreate(e: React.FormEvent) {
    e.preventDefault();
    try {
      // Hardcoded branch for now, as we don't have a getBranches API yet
      const payload = {
        ...formData,
        branchIds: ['b2c3d4e5-f6a7-8901-bcde-f12345678901'], 
      };

      await createUser(payload);
      setShowCreateModal(false);
      setFormData({
        username: '',
        password: '',
        fullName: '',
        role: 1,
        branchIds: [],
      });
      loadUsers(); // Refresh list
    } catch (err: any) {
      alert(err.message);
    }
  }

  if (loading) return <div className="p-8 text-white">Loading users...</div>;

  return (
    <div className="animate-fade-in space-y-6">
      <div className="flex justify-between items-center mb-8">
        <div>
          <h1 className="text-3xl font-bold text-white mb-2">
            User <span className="gradient-text">Management</span>
          </h1>
          <p className="text-white/40">Manage system access and roles.</p>
        </div>
        <button
          onClick={() => setShowCreateModal(true)}
          className="btn-primary"
        >
          <svg className="w-5 h-5 mr-2" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 4v16m8-8H4" />
          </svg>
          Create User
        </button>
      </div>

      {error && (
        <div className="p-4 rounded-xl bg-red-500/10 border border-red-500/20 text-red-300 text-sm">
          {error}
        </div>
      )}

      <div className="glass-card overflow-hidden">
        <table className="min-w-full divide-y divide-white/5">
          <thead className="bg-white/5">
            <tr>
              <th className="px-6 py-4 text-left text-xs font-semibold text-white/50 uppercase tracking-wider">
                Full Name
              </th>
              <th className="px-6 py-4 text-left text-xs font-semibold text-white/50 uppercase tracking-wider">
                Username
              </th>
              <th className="px-6 py-4 text-left text-xs font-semibold text-white/50 uppercase tracking-wider">
                Role
              </th>
              <th className="px-6 py-4 text-left text-xs font-semibold text-white/50 uppercase tracking-wider">
                Status
              </th>
            </tr>
          </thead>
          <tbody className="divide-y divide-white/5">
            {users.map((user) => (
              <tr key={user.id} className="hover:bg-white/5 transition-colors">
                <td className="px-6 py-4 whitespace-nowrap">
                  <div className="flex items-center">
                    <div className="w-8 h-8 rounded-full bg-gradient-to-br from-indigo-500 to-purple-600 flex items-center justify-center text-xs font-bold text-white mr-3">
                      {user.fullName.charAt(0)}
                    </div>
                    <div>
                      <div className="text-sm font-medium text-white">
                        {user.fullName}
                      </div>
                      <div className="text-xs text-white/40">{user.email}</div>
                    </div>
                  </div>
                </td>
                <td className="px-6 py-4 whitespace-nowrap text-sm text-white/70">
                  {user.username}
                </td>
                <td className="px-6 py-4 whitespace-nowrap">
                  <span className={`px-3 py-1 inline-flex text-xs leading-5 font-semibold rounded-full ${
                    user.role === 0 ? 'bg-purple-500/20 text-purple-300' :
                    user.role === 1 ? 'bg-blue-500/20 text-blue-300' :
                    'bg-gray-500/20 text-gray-300'
                  }`}>
                    {getRoleName(user.role)}
                  </span>
                </td>
                <td className="px-6 py-4 whitespace-nowrap">
                  <span
                    className={`px-3 py-1 inline-flex text-xs leading-5 font-semibold rounded-full ${
                      user.isActive
                        ? 'bg-emerald-500/20 text-emerald-300'
                        : 'bg-red-500/20 text-red-300'
                    }`}
                  >
                    {user.isActive ? 'Active' : 'Inactive'}
                  </span>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      {/* Create User Modal */}
      {showCreateModal && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4">
          <div className="absolute inset-0 bg-black/60 backdrop-blur-sm" onClick={() => setShowCreateModal(false)} />
          
          <div className="glass-card w-full max-w-md relative z-10 animate-scale-in p-8 ring-1 ring-white/10">
            <h2 className="text-2xl font-bold text-white mb-6">Create New User</h2>
            
            <form onSubmit={handleCreate} className="space-y-4">
              <div>
                <label className="block text-xs font-semibold text-white/50 uppercase tracking-wider mb-2">
                  Full Name
                </label>
                <input
                  type="text"
                  required
                  className="input-field"
                  value={formData.fullName}
                  onChange={(e) =>
                    setFormData({ ...formData, fullName: e.target.value })
                  }
                  placeholder="e.g. Dr. Sarah Smith"
                />
              </div>
              
              <div>
                <label className="block text-xs font-semibold text-white/50 uppercase tracking-wider mb-2">
                  Username
                </label>
                <input
                  type="text"
                  required
                  className="input-field"
                  value={formData.username}
                  onChange={(e) =>
                    setFormData({ ...formData, username: e.target.value })
                  }
                  placeholder="e.g. ssmith"
                />
              </div>
              
              <div>
                <label className="block text-xs font-semibold text-white/50 uppercase tracking-wider mb-2">
                  Password
                </label>
                <input
                  type="password"
                  required
                  className="input-field"
                  value={formData.password}
                  onChange={(e) =>
                    setFormData({ ...formData, password: e.target.value })
                  }
                  placeholder="••••••••"
                />
              </div>
              
              <div>
                <label className="block text-xs font-semibold text-white/50 uppercase tracking-wider mb-2">
                  Role
                </label>
                <select
                  className="input-field appearance-none"
                  value={formData.role}
                  onChange={(e) =>
                    setFormData({ ...formData, role: parseInt(e.target.value) })
                  }
                >
                  <option value={0} className="bg-slate-900 text-white">Admin</option>
                  <option value={1} className="bg-slate-900 text-white">User</option>
                  <option value={2} className="bg-slate-900 text-white">Viewer</option>
                </select>
              </div>

              <div className="flex justify-end space-x-3 mt-8 pt-6 border-t border-white/10">
                <button
                  type="button"
                  onClick={() => setShowCreateModal(false)}
                  className="px-4 py-2 rounded-lg text-white/60 hover:text-white hover:bg-white/5 transition-colors"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  className="btn-primary px-6"
                >
                  Create User
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}

function getRoleName(role: number) {
  switch (role) {
    case 0:
      return 'Admin';
    case 1:
      return 'User';
    case 2:
      return 'Viewer';
    default:
      return 'Unknown';
  }
}
